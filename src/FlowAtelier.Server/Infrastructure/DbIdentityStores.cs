using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using Identity.Authorization;
using Identity.Principals;
using Identity.Stores;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Infrastructure;

public sealed class DbUserPrincipal : IUserPrincipal
{
    public required Guid ID { get; init; }
    public required string RealName { get; init; }
}

/// <summary>
/// 【RBAC 数据源适配层】实现 Identity 底座的 3 个抽象接口（依赖倒置）：
/// 1. DbUserStore (IUserStore)               -> 登录时查 users 表，验证启用状态与 BCrypt 加盐密码
/// 2. DbUserRoleSource (IUserRoleSource)     -> 查 user_roles 表，获取用户的角色列表（RBAC0 的 UA 关系）
/// 3. DbRolePermissionSource (IRolePermissionSource) -> 查 role_permissions 表，获取角色的权限点并集（RBAC0 的 PA 关系）
/// 注：通过 IDbContextFactory 每次实时建连查库，避免单例中间件持有 Scoped DbContext，且修改权限后立即生效。
/// </summary>
public sealed class DbUserStore : IUserStore
{
    private readonly IDbContextFactory<FlowAtelierDbContext> _dbFactory;

    public DbUserStore(IDbContextFactory<FlowAtelierDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public IUserPrincipal? GetUser(string userName)
    {
        using FlowAtelierDbContext db = _dbFactory.CreateDbContext();
        string normalized = userName.Trim();
        UserEntity? user = db.Users.AsNoTracking()
            .FirstOrDefault(u => u.UserName == normalized);

        return user is null || !user.Enabled ? null : ToPrincipal(user);
    }

    public IUserPrincipal? ValidateUser(string userName, string password)
    {
        using FlowAtelierDbContext db = _dbFactory.CreateDbContext();
        string normalized = userName.Trim();
        UserEntity? user = db.Users.AsNoTracking()
            .FirstOrDefault(u => u.UserName == normalized);

        if (user is null || !user.Enabled)
            return null;

        bool valid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        return valid ? ToPrincipal(user) : null;
    }

    private static DbUserPrincipal ToPrincipal(UserEntity user) =>
        new() { ID = user.Id, RealName = user.UserName };
}

/// <summary>
/// RBAC0 用户-角色数据源（UA）：从数据库实时读取当前用户拥有的角色。
/// </summary>
public sealed class DbUserRoleSource : IUserRoleSource
{
    private readonly IDbContextFactory<FlowAtelierDbContext> _dbFactory;

    public DbUserRoleSource(IDbContextFactory<FlowAtelierDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public IReadOnlyCollection<string> GetRoles(Guid userId)
    {
        using FlowAtelierDbContext db = _dbFactory.CreateDbContext();
        return db.UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.Name)
            .ToArray();
    }
}

/// <summary>
/// RBAC0 角色-权限数据源（PA）：从数据库实时读取角色集合对应的全部权限点代码。
/// </summary>
public sealed class DbRolePermissionSource : IRolePermissionSource
{
    private readonly IDbContextFactory<FlowAtelierDbContext> _dbFactory;

    public DbRolePermissionSource(IDbContextFactory<FlowAtelierDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public IReadOnlyCollection<string> GetPermissions(IEnumerable<string> roles)
    {
        List<string> roleNames = roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToList();
        if (roleNames.Count == 0)
            return [];

        using FlowAtelierDbContext db = _dbFactory.CreateDbContext();
        return db.RolePermissions.AsNoTracking()
            .Where(rp => roleNames.Contains(rp.Role.Name))
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
