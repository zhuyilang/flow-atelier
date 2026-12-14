using System.Text;
using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Infrastructure;
using FlowAtelier.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Services;

/// <summary>
/// 图文档、文件夹、版本快照与回收站核心业务服务。
/// 落实规则：R2(默认私有)、R6(并发覆盖冲突提示)、R7(最近20版+回滚生成新版本)、
/// R8(30天回收站)、R9(删除文件夹图移至根目录)、R10(XML原样存储不解析)、T6(方法体内资源归属校验)。
/// </summary>
public sealed class DiagramService
{
    public const string DefaultEmptyDiagramXml =
        "<mxfile host=\"FlowAtelier\"><diagram id=\"page-1\" name=\"第1页\"><mxGraphModel dx=\"1024\" dy=\"768\" grid=\"1\" gridSize=\"10\" guides=\"1\" tooltips=\"1\" connect=\"1\" arrows=\"1\" fold=\"1\" page=\"1\" pageScale=\"1\" pageWidth=\"1169\" pageHeight=\"827\"><root><mxCell id=\"0\"/><mxCell id=\"1\" parent=\"0\"/></root></mxGraphModel></diagram></mxfile>";

    private readonly FlowAtelierDbContext _db;
    private readonly AuditLogService _audit;

    public DiagramService(FlowAtelierDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    // ───────────────────────── C1: 文件夹 ─────────────────────────

    public async Task<IReadOnlyList<FolderDto>> ListFoldersAsync(Guid userId)
    {
        List<FolderEntity> folders = await _db.Folders.AsNoTracking()
            .Where(f => f.OwnerId == userId)
            .OrderBy(f => f.Name)
            .ToListAsync();

        Dictionary<Guid, int> counts = await _db.Diagrams.AsNoTracking()
            .Where(d => d.OwnerId == userId && !d.IsDeleted && d.FolderId != null)
            .GroupBy(d => d.FolderId!.Value)
            .Select(g => new { FolderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.FolderId, x => x.Count);

        return folders.Select(f => new FolderDto(
            f.Id,
            f.Name,
            counts.GetValueOrDefault(f.Id, 0),
            f.CreatedAt,
            f.UpdatedAt)).ToList();
    }

    public async Task<FolderDto> CreateFolderAsync(Guid userId, string operatorName, string name)
    {
        string trimmed = NormalizeTitle(name, "文件夹名称");
        bool exists = await _db.Folders.AnyAsync(f => f.OwnerId == userId && f.Name == trimmed);
        if (exists)
            throw AppException.Conflict($"文件夹“{trimmed}”已存在。");

        FolderEntity folder = new() { OwnerId = userId, Name = trimmed };
        _db.Folders.Add(folder);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Folder.Create", "Folder", folder.Id.ToString(), folder.Name);
        return new FolderDto(folder.Id, folder.Name, 0, folder.CreatedAt, folder.UpdatedAt);
    }

    public async Task<FolderDto> RenameFolderAsync(Guid userId, string operatorName, Guid folderId, string newName)
    {
        string trimmed = NormalizeTitle(newName, "文件夹名称");
        FolderEntity folder = await _db.Folders.FirstOrDefaultAsync(f => f.Id == folderId)
            ?? throw AppException.NotFound("文件夹不存在。");

        // T6 第二道校验：资源归属
        if (folder.OwnerId != userId)
            throw AppException.Forbidden("无权修改他人的文件夹。");

        bool dup = await _db.Folders.AnyAsync(f => f.OwnerId == userId && f.Id != folderId && f.Name == trimmed);
        if (dup)
            throw AppException.Conflict($"文件夹“{trimmed}”已存在。");

        folder.Name = trimmed;
        folder.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Folder.Rename", "Folder", folder.Id.ToString(), folder.Name);
        int count = await _db.Diagrams.CountAsync(d => d.OwnerId == userId && !d.IsDeleted && d.FolderId == folder.Id);
        return new FolderDto(folder.Id, folder.Name, count, folder.CreatedAt, folder.UpdatedAt);
    }

    /// <summary>
    /// 删除文件夹：不删除其中的图，图全部移至根目录（R9）。
    /// </summary>
    public async Task DeleteFolderAsync(Guid userId, string operatorName, Guid folderId)
    {
        FolderEntity folder = await _db.Folders.FirstOrDefaultAsync(f => f.Id == folderId)
            ?? throw AppException.NotFound("文件夹不存在。");

        if (folder.OwnerId != userId)
            throw AppException.Forbidden("无权删除他人的文件夹。");

        List<DiagramEntity> diagrams = await _db.Diagrams
            .Where(d => d.FolderId == folderId)
            .ToListAsync();
        foreach (DiagramEntity d in diagrams)
            d.FolderId = null;

        _db.Folders.Remove(folder);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Folder.Delete", "Folder", folder.Id.ToString(), folder.Name, $"移出 {diagrams.Count} 张图至根目录");
    }

    // ───────────────────────── B7 / C3: 列表与全局搜索 ─────────────────────────

    public async Task<PagedResult<DiagramListItemDto>> ListMyDiagramsAsync(
        Guid userId,
        string? keyword,
        Guid? folderId,
        bool rootOnly,
        DateTime? createdFrom,
        DateTime? createdTo,
        string? sortBy,
        bool desc,
        int page = 1,
        int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<DiagramEntity> query = _db.Diagrams.AsNoTracking()
            .Include(d => d.Owner)
            .Include(d => d.Folder)
            .Include(d => d.Collaborators)
            .Include(d => d.ShareLinks)
            .Where(d => d.OwnerId == userId && !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(d => d.Title.Contains(keyword.Trim()));
        if (rootOnly)
            query = query.Where(d => d.FolderId == null);
        else if (folderId.HasValue)
            query = query.Where(d => d.FolderId == folderId.Value);
        if (createdFrom.HasValue)
            query = query.Where(d => d.CreatedAt >= createdFrom.Value);
        if (createdTo.HasValue)
            query = query.Where(d => d.CreatedAt <= createdTo.Value);

        query = (sortBy?.ToLowerInvariant(), desc) switch
        {
            ("title", false) => query.OrderBy(d => d.Title),
            ("title", true) => query.OrderByDescending(d => d.Title),
            ("createdat", false) => query.OrderBy(d => d.CreatedAt),
            ("createdat", true) => query.OrderByDescending(d => d.CreatedAt),
            (_, false) => query.OrderBy(d => d.UpdatedAt),
            _ => query.OrderByDescending(d => d.UpdatedAt)
        };

        int total = await query.CountAsync();
        List<DiagramEntity> rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        DateTime now = DateTime.UtcNow;

        return new PagedResult<DiagramListItemDto>(
            rows.Select(d => ToListItem(d, "Owner", now)).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task<PagedResult<DiagramListItemDto>> ListSharedWithMeAsync(Guid userId, string? keyword, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<DiagramCollaboratorEntity> query = _db.DiagramCollaborators.AsNoTrackingWithIdentityResolution()
            .Include(c => c.Diagram).ThenInclude(d => d.Owner)
            .Include(c => c.Diagram).ThenInclude(d => d.Folder)
            .Include(c => c.Diagram).ThenInclude(d => d.Collaborators)
            .Include(c => c.Diagram).ThenInclude(d => d.ShareLinks)
            .Where(c => c.UserId == userId && !c.Diagram.IsDeleted);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(c => c.Diagram.Title.Contains(keyword.Trim()));

        int total = await query.CountAsync();
        List<DiagramCollaboratorEntity> rows = await query
            .OrderByDescending(c => c.Diagram.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        DateTime now = DateTime.UtcNow;
        return new PagedResult<DiagramListItemDto>(
            rows.Select(c => ToListItem(c.Diagram, c.AccessLevel, now)).ToList(),
            total,
            page,
            pageSize);
    }

    // ───────────────────────── B1 / B2 / B3 / B4 / B5 / B6 / C2 / F2 ─────────────────────────

    public async Task<DiagramDetailDto> CreateDiagramAsync(Guid userId, string operatorName, CreateDiagramRequest req)
    {
        string title = NormalizeTitle(req.Title, "图标题");
        if (req.FolderId.HasValue)
            await EnsureFolderOwnedAsync(userId, req.FolderId.Value);

        string xml = string.IsNullOrEmpty(req.XmlContent) ? DefaultEmptyDiagramXml : req.XmlContent;
        int sizeBytes = ValidateXmlSizeOnly(xml);

        DateTime now = DateTime.UtcNow;
        DiagramEntity diagram = new()
        {
            Title = title,
            OwnerId = userId,
            FolderId = req.FolderId,
            XmlContent = xml,
            XmlSizeBytes = sizeBytes,
            CurrentVersion = 1,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Diagrams.Add(diagram);
        _db.DiagramVersions.Add(new DiagramVersionEntity
        {
            DiagramId = diagram.Id,
            VersionNumber = 1,
            XmlContent = xml,
            XmlSizeBytes = sizeBytes,
            SavedByUserId = userId,
            Note = "初始创建",
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        await _audit.WriteAsync(userId, operatorName, "Diagram.Create", "Diagram", diagram.Id.ToString(), diagram.Title);

        return await GetDiagramDetailAsync(userId, diagram.Id);
    }

    public async Task<DiagramDetailDto> GetDiagramDetailAsync(Guid userId, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.AsNoTracking()
            .Include(d => d.Owner)
            .Include(d => d.Folder)
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在或已移入回收站。");

        // T6 第二道校验：仅所有者或已授权协作者可读取（管理员亦不可越权读取他人图内容）
        string accessRole = ResolveAccessRole(diagram, userId);

        return new DiagramDetailDto(
            diagram.Id,
            diagram.Title,
            diagram.OwnerId,
            diagram.Owner.DisplayName,
            diagram.FolderId,
            diagram.Folder?.Name,
            diagram.XmlContent,
            diagram.XmlSizeBytes,
            diagram.CurrentVersion,
            accessRole,
            diagram.CreatedAt,
            diagram.UpdatedAt);
    }

    /// <summary>
    /// B3 保存：含 R6 并发冲突检测（返回 409 + 服务端当前版本，不得静默覆盖）与 R7 最近 20 版快照淘汰策略。
    /// </summary>
    public async Task<DiagramDetailDto> SaveDiagramAsync(Guid userId, string operatorName, Guid diagramId, SaveDiagramRequest req)
    {
        if (string.IsNullOrEmpty(req.XmlContent))
            throw AppException.BadRequest("图内容不能为空。");
        int sizeBytes = ValidateXmlSizeOnly(req.XmlContent);

        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在或已移入回收站。");

        // T6 第二道校验：仅所有者或编辑协作者可保存
        EnsureCanEdit(diagram, userId);

        // R6 并发保存检测：加载版本落后且未显式确认强制覆盖时，拒绝静默覆盖
        if (!req.ForceOverwrite && req.BaseVersion != diagram.CurrentVersion)
        {
            throw AppException.Conflict(
                $"该图已被更新至版本 v{diagram.CurrentVersion}（您基于 v{req.BaseVersion} 编辑），请确认是否覆盖或放弃当前修改。",
                "VERSION_CONFLICT",
                new
                {
                    serverVersion = diagram.CurrentVersion,
                    baseVersion = req.BaseVersion,
                    serverUpdatedAt = diagram.UpdatedAt
                });
        }

        DateTime now = DateTime.UtcNow;
        int nextVersion = diagram.CurrentVersion + 1;
        diagram.XmlContent = req.XmlContent;
        diagram.XmlSizeBytes = sizeBytes;
        diagram.CurrentVersion = nextVersion;
        diagram.UpdatedAt = now;

        _db.DiagramVersions.Add(new DiagramVersionEntity
        {
            DiagramId = diagram.Id,
            VersionNumber = nextVersion,
            XmlContent = req.XmlContent,
            XmlSizeBytes = sizeBytes,
            SavedByUserId = userId,
            Note = req.ForceOverwrite ? (req.Note ?? "强制覆盖保存") : req.Note,
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        await PruneOldVersionsAsync(diagram.Id);

        await _audit.WriteAsync(userId, operatorName, "Diagram.Save", "Diagram", diagram.Id.ToString(), diagram.Title, $"保存版本 v{nextVersion}");
        return await GetDiagramDetailAsync(userId, diagram.Id);
    }

    public async Task RenameDiagramAsync(Guid userId, string operatorName, Guid diagramId, string newTitle)
    {
        string trimmed = NormalizeTitle(newTitle, "图标题");
        DiagramEntity diagram = await _db.Diagrams.FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureOwner(diagram, userId, "仅所有者可重命名该图。");

        diagram.Title = trimmed;
        diagram.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.Rename", "Diagram", diagram.Id.ToString(), diagram.Title);
    }

    public async Task MoveDiagramAsync(Guid userId, string operatorName, Guid diagramId, Guid? targetFolderId)
    {
        DiagramEntity diagram = await _db.Diagrams.FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureOwner(diagram, userId, "仅所有者可移动该图。");

        if (targetFolderId.HasValue)
            await EnsureFolderOwnedAsync(userId, targetFolderId.Value);

        diagram.FolderId = targetFolderId;
        diagram.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.Move", "Diagram", diagram.Id.ToString(), diagram.Title);
    }

    /// <summary>
    /// B5 复制：另存为副本，副本归当前操作者所有。
    /// </summary>
    public async Task<DiagramDetailDto> CopyDiagramAsync(Guid userId, string operatorName, Guid diagramId, CopyDiagramRequest req)
    {
        DiagramEntity source = await _db.Diagrams.AsNoTracking()
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("源图文档不存在。");

        EnsureCanEdit(source, userId);

        string title = string.IsNullOrWhiteSpace(req.NewTitle) ? $"{source.Title} - 副本" : NormalizeTitle(req.NewTitle, "副本标题");
        if (req.FolderId.HasValue)
            await EnsureFolderOwnedAsync(userId, req.FolderId.Value);

        return await CreateDiagramAsync(userId, operatorName, new CreateDiagramRequest(title, req.FolderId, source.XmlContent));
    }

    // ───────────────────────── D1 / D2: 版本历史与回滚 ─────────────────────────

    public async Task<IReadOnlyList<DiagramVersionItemDto>> ListVersionsAsync(Guid userId, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.AsNoTracking()
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureCanEdit(diagram, userId);

        return await _db.DiagramVersions.AsNoTracking()
            .Include(v => v.SavedByUser)
            .Where(v => v.DiagramId == diagramId)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new DiagramVersionItemDto(
                v.Id,
                v.VersionNumber,
                v.XmlSizeBytes,
                v.SavedByUser.DisplayName,
                v.Note,
                v.CreatedAt))
            .ToListAsync();
    }

    public async Task<DiagramVersionDetailDto> GetVersionDetailAsync(Guid userId, Guid diagramId, int versionNumber)
    {
        DiagramEntity diagram = await _db.Diagrams.AsNoTracking()
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureCanEdit(diagram, userId);

        DiagramVersionEntity ver = await _db.DiagramVersions.AsNoTracking()
            .Include(v => v.SavedByUser)
            .FirstOrDefaultAsync(v => v.DiagramId == diagramId && v.VersionNumber == versionNumber)
            ?? throw AppException.NotFound($"未找到版本 v{versionNumber}。");

        return new DiagramVersionDetailDto(ver.Id, ver.VersionNumber, ver.XmlContent, ver.SavedByUser.DisplayName, ver.Note, ver.CreatedAt);
    }

    /// <summary>
    /// R7 回滚：回滚至历史版本会生成一个新的版本快照，不销毁任何已有历史记录。
    /// </summary>
    public async Task<DiagramDetailDto> RollbackVersionAsync(Guid userId, string operatorName, Guid diagramId, int targetVersion)
    {
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureCanEdit(diagram, userId);

        DiagramVersionEntity snapshot = await _db.DiagramVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.DiagramId == diagramId && v.VersionNumber == targetVersion)
            ?? throw AppException.NotFound($"目标版本 v{targetVersion} 不存在。");

        DateTime now = DateTime.UtcNow;
        int newVersion = diagram.CurrentVersion + 1;

        diagram.XmlContent = snapshot.XmlContent;
        diagram.XmlSizeBytes = snapshot.XmlSizeBytes;
        diagram.CurrentVersion = newVersion;
        diagram.UpdatedAt = now;

        _db.DiagramVersions.Add(new DiagramVersionEntity
        {
            DiagramId = diagram.Id,
            VersionNumber = newVersion,
            XmlContent = snapshot.XmlContent,
            XmlSizeBytes = snapshot.XmlSizeBytes,
            SavedByUserId = userId,
            Note = $"回滚自 v{targetVersion}",
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        await PruneOldVersionsAsync(diagram.Id);

        await _audit.WriteAsync(userId, operatorName, "Diagram.Rollback", "Diagram", diagram.Id.ToString(), diagram.Title, $"从 v{targetVersion} 回滚并生成 v{newVersion}");
        return await GetDiagramDetailAsync(userId, diagram.Id);
    }

    // ───────────────────────── B6 / D3 / R8: 回收站 ─────────────────────────

    public async Task SoftDeleteDiagramAsync(Guid userId, string operatorName, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        EnsureOwner(diagram, userId, "仅所有者可删除该图（编辑协作者无权删除，R4）。");

        diagram.IsDeleted = true;
        diagram.DeletedAt = DateTime.UtcNow;
        diagram.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.Delete", "Diagram", diagram.Id.ToString(), diagram.Title, "移入回收站");
    }

    public async Task<PagedResult<DiagramListItemDto>> ListTrashAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        await PurgeExpiredTrashAsync();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<DiagramEntity> query = _db.Diagrams.AsNoTracking()
            .Include(d => d.Owner)
            .Include(d => d.Folder)
            .Include(d => d.Collaborators)
            .Include(d => d.ShareLinks)
            .Where(d => d.OwnerId == userId && d.IsDeleted);

        int total = await query.CountAsync();
        List<DiagramEntity> rows = await query
            .OrderByDescending(d => d.DeletedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        DateTime now = DateTime.UtcNow;
        return new PagedResult<DiagramListItemDto>(
            rows.Select(d => ToListItem(d, "Owner", now)).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task RestoreDiagramAsync(Guid userId, string operatorName, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.FirstOrDefaultAsync(d => d.Id == diagramId && d.IsDeleted)
            ?? throw AppException.NotFound("回收站中未找到该图文档。");

        EnsureOwner(diagram, userId, "仅所有者可还原该图。");

        diagram.IsDeleted = false;
        diagram.DeletedAt = null;
        diagram.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.Restore", "Diagram", diagram.Id.ToString(), diagram.Title);
    }

    public async Task PermanentDeleteDiagramAsync(Guid userId, string operatorName, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.FirstOrDefaultAsync(d => d.Id == diagramId && d.IsDeleted)
            ?? throw AppException.NotFound("回收站中未找到该图文档。");

        EnsureOwner(diagram, userId, "仅所有者可彻底删除该图。");

        string title = diagram.Title;
        _db.Diagrams.Remove(diagram);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.PermanentDelete", "Diagram", diagramId.ToString(), title, "彻底删除");
    }

    public async Task<int> PurgeExpiredTrashAsync()
    {
        DateTime cutoff = DateTime.UtcNow.AddDays(-SystemLimits.TrashRetentionDays);
        List<DiagramEntity> expired = await _db.Diagrams
            .Where(d => d.IsDeleted && d.DeletedAt != null && d.DeletedAt < cutoff)
            .ToListAsync();

        if (expired.Count == 0)
            return 0;

        _db.Diagrams.RemoveRange(expired);
        await _db.SaveChangesAsync();
        return expired.Count;
    }

    // ───────────────────────── 内部辅助 ─────────────────────────

    private async Task PruneOldVersionsAsync(Guid diagramId)
    {
        List<DiagramVersionEntity> excess = await _db.DiagramVersions
            .Where(v => v.DiagramId == diagramId)
            .OrderByDescending(v => v.VersionNumber)
            .Skip(SystemLimits.MaxVersionSnapshots)
            .ToListAsync();

        if (excess.Count > 0)
        {
            _db.DiagramVersions.RemoveRange(excess);
            await _db.SaveChangesAsync();
        }
    }

    private async Task EnsureFolderOwnedAsync(Guid userId, Guid folderId)
    {
        FolderEntity? folder = await _db.Folders.AsNoTracking().FirstOrDefaultAsync(f => f.Id == folderId);
        if (folder is null || folder.OwnerId != userId)
            throw AppException.Forbidden("目标文件夹不存在或无权访问。");
    }

    private static string ResolveAccessRole(DiagramEntity diagram, Guid userId)
    {
        if (diagram.OwnerId == userId)
            return "Owner";

        DiagramCollaboratorEntity? collab = diagram.Collaborators.FirstOrDefault(c => c.UserId == userId);
        if (collab is not null)
            return collab.AccessLevel;

        throw AppException.Forbidden("您无权查看或访问他人的私有图文档。");
    }

    private static void EnsureCanEdit(DiagramEntity diagram, Guid userId)
    {
        if (diagram.OwnerId == userId)
            return;

        bool isEditor = diagram.Collaborators.Any(c => c.UserId == userId && c.AccessLevel == CollaboratorAccess.Edit);
        if (!isEditor)
            throw AppException.Forbidden("您没有该图文档的编辑权限。");
    }

    private static void EnsureOwner(DiagramEntity diagram, Guid userId, string message)
    {
        if (diagram.OwnerId != userId)
            throw AppException.Forbidden(message);
    }

    /// <summary>
    /// R10 & T4：绝不解析 XML，仅检查 UTF-8 字节体积不超过 5 MB。
    /// </summary>
    private static int ValidateXmlSizeOnly(string xml)
    {
        int bytes = Encoding.UTF8.GetByteCount(xml);
        if (bytes > SystemLimits.MaxDiagramXmlBytes)
            throw AppException.BadRequest("单图内容超过 5 MB 上限，无法保存。");
        return bytes;
    }

    private static string NormalizeTitle(string? raw, string fieldName)
    {
        string trimmed = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
            throw AppException.BadRequest($"{fieldName}不能为空。");
        if (trimmed.Length > 180)
            throw AppException.BadRequest($"{fieldName}长度不能超过 180 个字符。");
        return trimmed;
    }

    private static DiagramListItemDto ToListItem(DiagramEntity d, string accessRole, DateTime now)
    {
        ShareLinkEntity? activeLink = d.ShareLinks
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefault(s => !s.IsRevoked && (s.ExpiresAt == null || s.ExpiresAt > now));

        return new DiagramListItemDto(
            d.Id,
            d.Title,
            d.OwnerId,
            d.Owner.DisplayName,
            d.FolderId,
            d.Folder?.Name,
            d.XmlSizeBytes,
            d.CurrentVersion,
            activeLink is not null,
            activeLink?.VisitCount ?? 0,
            d.Collaborators.Count,
            accessRole,
            d.CreatedAt,
            d.UpdatedAt,
            d.DeletedAt);
    }
}
