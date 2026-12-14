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
/// 接入原样复用的 Identity 类库：基于 MySQL/EF Core 验证用户与密码（BCrypt 加盐哈希，T5）。
/// 通过 IDbContextFactory 避免 Singleton 依赖 Scoped DbContext 的生命周期冲突。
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
