using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Infrastructure;
using FlowAtelier.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Services;

/// <summary>
/// A1-A5 RBAC0 账号、角色、权限管理，以及管理员全站元数据只读查询服务。
/// </summary>
public sealed class RbacAdminService
{
    private readonly FlowAtelierDbContext _db;
    private readonly AuditLogService _audit;

    public RbacAdminService(FlowAtelierDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId)
    {
        UserEntity? user = await _db.Users.AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            throw AppException.NotFound("用户不存在。");

        return ToUserDto(user);
    }

    public async Task ChangeOwnPasswordAsync(Guid userId, ChangePasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.OldPassword) || string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
            throw AppException.BadRequest("新密码长度不得少于 6 位。");

        UserEntity user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw AppException.NotFound("用户不存在。");

        if (!BCrypt.Net.BCrypt.Verify(req.OldPassword, user.PasswordHash))
            throw AppException.BadRequest("原密码不正确。", "INVALID_OLD_PASSWORD");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(user.Id, user.UserName, "Auth.ChangePassword", "User", user.Id.ToString(), user.UserName);
    }

    public async Task<PagedResult<UserDto>> ListUsersAsync(string? keyword, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<UserEntity> query = _db.Users.AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            string kw = keyword.Trim();
            query = query.Where(u => u.UserName.Contains(kw) || u.DisplayName.Contains(kw));
        }

        int total = await query.CountAsync();
        List<UserEntity> rows = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<UserDto>(rows.Select(ToUserDto).ToList(), total, page, pageSize);
    }

    public async Task<UserDto> CreateUserAsync(Guid operatorId, string operatorName, CreateUserRequest req)
    {
        string userName = req.UserName?.Trim() ?? string.Empty;
        string displayName = req.DisplayName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(displayName))
            throw AppException.BadRequest("用户名与显示名不能为空。");
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            throw AppException.BadRequest("初始密码长度不得少于 6 位。");

        bool exists = await _db.Users.AnyAsync(u => u.UserName == userName);
        if (exists)
            throw AppException.Conflict($"用户名“{userName}”已存在。");

        List<Guid> roleIds = req.RoleIds is { Count: > 0 } ? req.RoleIds.Distinct().ToList() : [BuiltInRoles.UserId];
        // Guest 为匿名访客角色，不可直接赋予注册账号
        if (roleIds.Contains(BuiltInRoles.GuestId))
            throw AppException.BadRequest("访客（Guest）为匿名角色，不可分配给注册账号。");

        int validRoleCount = await _db.Roles.CountAsync(r => roleIds.Contains(r.Id));
        if (validRoleCount != roleIds.Count)
            throw AppException.BadRequest("包含无效的角色编号。");

        UserEntity user = new()
        {
            UserName = userName,
            DisplayName = displayName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Enabled = true
        };
        _db.Users.Add(user);
        foreach (Guid roleId in roleIds)
            _db.UserRoles.Add(new UserRoleEntity { UserId = user.Id, RoleId = roleId });

        await _db.SaveChangesAsync();
        await _audit.WriteAsync(operatorId, operatorName, "User.Create", "User", user.Id.ToString(), user.UserName);

        return await GetUserByIdAsync(user.Id);
    }

    public async Task SetUserEnabledAsync(Guid operatorId, string operatorName, Guid targetUserId, bool enabled)
    {
        if (operatorId == targetUserId && !enabled)
            throw AppException.BadRequest("不能停用当前登录的管理员账号。");

        UserEntity user = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId)
            ?? throw AppException.NotFound("用户不存在。");

        user.Enabled = enabled;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(operatorId, operatorName, enabled ? "User.Enable" : "User.Disable", "User", user.Id.ToString(), user.UserName);
    }

    public async Task ResetPasswordAsync(Guid operatorId, string operatorName, Guid targetUserId, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw AppException.BadRequest("重置密码长度不得少于 6 位。");

        UserEntity user = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId)
            ?? throw AppException.NotFound("用户不存在。");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(operatorId, operatorName, "User.ResetPassword", "User", user.Id.ToString(), user.UserName);
    }

    public async Task AssignUserRolesAsync(Guid operatorId, string operatorName, Guid targetUserId, List<Guid> roleIds)
    {
        if (roleIds is null || roleIds.Count == 0)
            throw AppException.BadRequest("至少需要为用户保留一个角色。");
        if (roleIds.Contains(BuiltInRoles.GuestId))
            throw AppException.BadRequest("访客（Guest）为匿名角色，不可分配给注册账号。");

        UserEntity user = await _db.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == targetUserId)
            ?? throw AppException.NotFound("用户不存在。");

        List<Guid> distinct = roleIds.Distinct().ToList();
        int validCount = await _db.Roles.CountAsync(r => distinct.Contains(r.Id));
        if (validCount != distinct.Count)
            throw AppException.BadRequest("包含无效的角色编号。");

        _db.UserRoles.RemoveRange(user.UserRoles);
        foreach (Guid roleId in distinct)
            _db.UserRoles.Add(new UserRoleEntity { UserId = user.Id, RoleId = roleId });

        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.WriteAsync(operatorId, operatorName, "User.AssignRoles", "User", user.Id.ToString(), user.UserName);
    }

    public async Task<IReadOnlyList<RoleDto>> ListRolesAsync()
    {
        List<RoleEntity> roles = await _db.Roles.AsNoTracking()
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Id)
            .ToListAsync();

        return roles.Select(r => new RoleDto(
            r.Id,
            r.Name,
            r.Description,
            r.IsBuiltIn,
            r.RolePermissions.Select(rp => rp.Permission.Code).OrderBy(c => c).ToList()
        )).ToList();
    }

    public async Task<IReadOnlyList<PermissionDto>> ListPermissionsAsync()
    {
        return await _db.Permissions.AsNoTracking()
            .OrderBy(p => p.Code)
            .Select(p => new PermissionDto(p.Id, p.Code, p.Description))
            .ToListAsync();
    }

    public async Task AssignRolePermissionsAsync(Guid operatorId, string operatorName, Guid roleId, List<Guid> permissionIds)
    {
        RoleEntity role = await _db.Roles.Include(r => r.RolePermissions).FirstOrDefaultAsync(r => r.Id == roleId)
            ?? throw AppException.NotFound("角色不存在。");

        List<Guid> distinct = (permissionIds ?? []).Distinct().ToList();
        int validCount = await _db.Permissions.CountAsync(p => distinct.Contains(p.Id));
        if (validCount != distinct.Count)
            throw AppException.BadRequest("包含无效的权限点编号。");

        _db.RolePermissions.RemoveRange(role.RolePermissions);
        foreach (Guid permId in distinct)
            _db.RolePermissions.Add(new RolePermissionEntity { RoleId = role.Id, PermissionId = permId });

        await _db.SaveChangesAsync();
        await _audit.WriteAsync(operatorId, operatorName, "Role.AssignPermissions", "Role", role.Id.ToString(), role.Name);
    }

    /// <summary>
    /// 管理员全站图文档元数据视图：显式仅投影元数据字段，绝不查询或返回 XmlContent（角色边界硬约束）。
    /// </summary>
    public async Task<PagedResult<AdminDiagramMetadataDto>> ListAllDiagramMetadataAsync(string? keyword, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<DiagramEntity> query = _db.Diagrams.AsNoTracking().Include(d => d.Owner);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            string kw = keyword.Trim();
            query = query.Where(d => d.Title.Contains(kw) || d.Owner.UserName.Contains(kw) || d.Owner.DisplayName.Contains(kw));
        }

        int total = await query.CountAsync();
        List<AdminDiagramMetadataDto> items = await query
            .OrderByDescending(d => d.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new AdminDiagramMetadataDto(
                d.Id,
                d.Title,
                d.Owner.UserName,
                d.Owner.DisplayName,
                d.XmlSizeBytes,
                d.CurrentVersion,
                d.IsDeleted,
                d.CreatedAt,
                d.UpdatedAt))
            .ToListAsync();

        return new PagedResult<AdminDiagramMetadataDto>(items, total, page, pageSize);
    }

    private static UserDto ToUserDto(UserEntity user) => new(
        user.Id,
        user.UserName,
        user.DisplayName,
        user.Enabled,
        user.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToList(),
        user.CreatedAt,
        user.UpdatedAt);
}
