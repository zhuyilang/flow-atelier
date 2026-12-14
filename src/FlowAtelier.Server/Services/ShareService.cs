using System.Security.Cryptography;
using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Infrastructure;
using FlowAtelier.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Services;

/// <summary>
/// E1-E5 分享链接、协作者授权与所有权转交服务。
/// 落实规则：R2(默认私有)、R3(只读链接/有效期/随时撤销)、R4(协作者View/Edit边界)、
/// R5(所有权唯一，转交后原所有者降为编辑协作者)、T7(匿名端点三项校验)。
/// </summary>
public sealed class ShareService
{
    private readonly FlowAtelierDbContext _db;
    private readonly AuditLogService _audit;

    public ShareService(FlowAtelierDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ShareStatusDto> GetShareStatusAsync(Guid userId, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams.AsNoTracking()
            .Include(d => d.ShareLinks)
            .Include(d => d.Collaborators).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可查看与管理分享状态。");

        DateTime now = DateTime.UtcNow;
        ShareLinkEntity? latest = diagram.ShareLinks
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefault(s => !s.IsRevoked && (s.ExpiresAt == null || s.ExpiresAt > now));

        ShareLinkDto? linkDto = latest is null ? null : ToShareLinkDto(latest, now);
        List<CollaboratorDto> collabs = diagram.Collaborators
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CollaboratorDto(c.Id, c.UserId, c.User.UserName, c.User.DisplayName, c.AccessLevel, c.UpdatedAt))
            .ToList();

        return new ShareStatusDto(linkDto, collabs);
    }

    public async Task<ShareLinkDto> CreateOrReplaceShareLinkAsync(Guid userId, string operatorName, Guid diagramId, int? validDays)
    {
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.ShareLinks)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可生成分享链接（R4）。");

        if (validDays.HasValue && (validDays.Value < 1 || validDays.Value > 365))
            throw AppException.BadRequest("分享链接有效期须在 1 到 365 天之间，或留空表示不设期限。");

        DateTime now = DateTime.UtcNow;
        // 将旧的未撤销链接标记为撤销，保证同一时刻只存在一条有效链接
        foreach (ShareLinkEntity old in diagram.ShareLinks.Where(s => !s.IsRevoked))
        {
            old.IsRevoked = true;
            old.RevokedAt = now;
        }

        string token = GenerateSecureToken();
        ShareLinkEntity link = new()
        {
            DiagramId = diagram.Id,
            Token = token,
            ExpiresAt = validDays.HasValue ? now.AddDays(validDays.Value) : null,
            IsRevoked = false,
            VisitCount = 0,
            CreatedByUserId = userId,
            CreatedAt = now
        };
        _db.ShareLinks.Add(link);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "ShareLink.Create", "ShareLink", link.Id.ToString(), diagram.Title,
            validDays.HasValue ? $"有效期 {validDays} 天" : "不设有效期");

        return ToShareLinkDto(link, now);
    }

    public async Task RevokeShareLinkAsync(Guid userId, string operatorName, Guid diagramId)
    {
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.ShareLinks)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可撤销分享链接。");

        DateTime now = DateTime.UtcNow;
        List<ShareLinkEntity> activeLinks = diagram.ShareLinks.Where(s => !s.IsRevoked).ToList();
        foreach (ShareLinkEntity link in activeLinks)
        {
            link.IsRevoked = true;
            link.RevokedAt = now;
        }
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "ShareLink.Revoke", "ShareLink", diagram.Id.ToString(), diagram.Title, "撤销全部分享链接");
    }

    /// <summary>
    /// E2 & T7：匿名访客通过分享链接只读浏览。
    /// 必须同时通过三项校验：1) Token 存在有效；2) 未过期；3) 未撤销（且关联图未删除）。
    /// </summary>
    public async Task<GuestDiagramDto> ViewByShareTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw AppException.Unauthorized("分享链接无效或缺失访问令牌。", "SHARE_TOKEN_INVALID");

        ShareLinkEntity? link = await _db.ShareLinks
            .Include(s => s.Diagram).ThenInclude(d => d.Owner)
            .FirstOrDefaultAsync(s => s.Token == token.Trim());

        if (link is null)
            throw AppException.NotFound("分享链接无效或不存在。", "SHARE_TOKEN_INVALID");

        if (link.IsRevoked)
            throw AppException.Forbidden("该分享链接已被所有者撤销，无法访问。", "SHARE_TOKEN_REVOKED");

        DateTime now = DateTime.UtcNow;
        if (link.ExpiresAt.HasValue && link.ExpiresAt.Value <= now)
            throw AppException.Forbidden("该分享链接已过期，无法访问。", "SHARE_TOKEN_EXPIRED");

        if (link.Diagram.IsDeleted)
            throw AppException.NotFound("被分享的图文档已被删除。", "DIAGRAM_DELETED");

        link.VisitCount += 1;
        await _db.SaveChangesAsync();

        return new GuestDiagramDto(
            link.Diagram.Title,
            link.Diagram.Owner.DisplayName,
            link.Diagram.XmlContent,
            link.Diagram.CurrentVersion,
            link.Diagram.UpdatedAt);
    }

    public async Task<CollaboratorDto> AddCollaboratorAsync(Guid userId, string operatorName, Guid diagramId, AddCollaboratorRequest req)
    {
        string level = NormalizeAccessLevel(req.AccessLevel);
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可管理协作者（R4）。");

        string targetName = req.UserName?.Trim() ?? string.Empty;
        UserEntity targetUser = await _db.Users.FirstOrDefaultAsync(u => u.UserName == targetName && u.Enabled)
            ?? throw AppException.NotFound($"未找到可用用户“{targetName}”。");

        if (targetUser.Id == diagram.OwnerId)
            throw AppException.BadRequest("所有者本身无需添加为协作者。");

        if (diagram.Collaborators.Any(c => c.UserId == targetUser.Id))
            throw AppException.Conflict($"用户“{targetName}”已是该图的协作者。");

        DateTime now = DateTime.UtcNow;
        DiagramCollaboratorEntity collab = new()
        {
            DiagramId = diagram.Id,
            UserId = targetUser.Id,
            AccessLevel = level,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.DiagramCollaborators.Add(collab);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Collaborator.Add", "Diagram", diagram.Id.ToString(), diagram.Title, $"添加协作者 {targetUser.UserName}({level})");
        return new CollaboratorDto(collab.Id, targetUser.Id, targetUser.UserName, targetUser.DisplayName, collab.AccessLevel, collab.UpdatedAt);
    }

    public async Task UpdateCollaboratorAsync(Guid userId, string operatorName, Guid diagramId, Guid collaboratorUserId, string accessLevel)
    {
        string level = NormalizeAccessLevel(accessLevel);
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可修改协作者权限。");

        DiagramCollaboratorEntity collab = diagram.Collaborators.FirstOrDefault(c => c.UserId == collaboratorUserId)
            ?? throw AppException.NotFound("未找到指定协作者。");

        collab.AccessLevel = level;
        collab.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Collaborator.Update", "Diagram", diagram.Id.ToString(), diagram.Title, $"调整 {collab.User.UserName} 权限为 {level}");
    }

    public async Task RemoveCollaboratorAsync(Guid userId, string operatorName, Guid diagramId, Guid collaboratorUserId)
    {
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可移除协作者。");

        DiagramCollaboratorEntity collab = diagram.Collaborators.FirstOrDefault(c => c.UserId == collaboratorUserId)
            ?? throw AppException.NotFound("未找到指定协作者。");

        string removedName = collab.User.UserName;
        _db.DiagramCollaborators.Remove(collab);
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Collaborator.Remove", "Diagram", diagram.Id.ToString(), diagram.Title, $"移除协作者 {removedName}");
    }

    /// <summary>
    /// E4 & R5：转交所有权。原所有者自动降为编辑协作者（Edit），不再保留所有者特权。
    /// </summary>
    public async Task TransferOwnershipAsync(Guid userId, string operatorName, Guid diagramId, string targetUserName)
    {
        DiagramEntity diagram = await _db.Diagrams
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == diagramId && !d.IsDeleted)
            ?? throw AppException.NotFound("图文档不存在。");

        if (diagram.OwnerId != userId)
            throw AppException.Forbidden("仅所有者可转交所有权（R4/R5）。");

        string normalized = targetUserName?.Trim() ?? string.Empty;
        UserEntity newOwner = await _db.Users.FirstOrDefaultAsync(u => u.UserName == normalized && u.Enabled)
            ?? throw AppException.NotFound($"目标用户“{normalized}”不存在或已停用。");

        if (newOwner.Id == userId)
            throw AppException.BadRequest("不能将所有权转交给自己。");

        // 新所有者如果原在协作者表中，先移除
        DiagramCollaboratorEntity? existingNewOwnerCollab = diagram.Collaborators.FirstOrDefault(c => c.UserId == newOwner.Id);
        if (existingNewOwnerCollab is not null)
            _db.DiagramCollaborators.Remove(existingNewOwnerCollab);

        // 原所有者降为编辑协作者
        DateTime now = DateTime.UtcNow;
        if (!diagram.Collaborators.Any(c => c.UserId == userId))
        {
            _db.DiagramCollaborators.Add(new DiagramCollaboratorEntity
            {
                DiagramId = diagram.Id,
                UserId = userId,
                AccessLevel = CollaboratorAccess.Edit,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        // 转交后归入新所有者的根目录（不跨用户引用原文件夹）
        diagram.OwnerId = newOwner.Id;
        diagram.FolderId = null;
        diagram.UpdatedAt = now;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(userId, operatorName, "Diagram.Transfer", "Diagram", diagram.Id.ToString(), diagram.Title, $"所有权转交给 {newOwner.UserName}，原所有者降为编辑协作者");
    }

    private static string NormalizeAccessLevel(string? raw)
    {
        if (string.Equals(raw, CollaboratorAccess.View, StringComparison.OrdinalIgnoreCase))
            return CollaboratorAccess.View;
        if (string.Equals(raw, CollaboratorAccess.Edit, StringComparison.OrdinalIgnoreCase))
            return CollaboratorAccess.Edit;
        throw AppException.BadRequest("协作者权限只能是 View（查看）或 Edit（编辑）。");
    }

    private static string GenerateSecureToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static ShareLinkDto ToShareLinkDto(ShareLinkEntity link, DateTime now)
    {
        bool isValid = !link.IsRevoked && (link.ExpiresAt == null || link.ExpiresAt > now);
        return new ShareLinkDto(link.Id, link.Token, link.ExpiresAt, link.IsRevoked, isValid, link.VisitCount, link.CreatedAt);
    }
}
