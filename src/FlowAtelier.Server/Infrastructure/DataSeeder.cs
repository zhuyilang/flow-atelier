using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Infrastructure;

/// <summary>
/// 初始化数据库表结构、三类内置角色（Guest/User/Admin）、11 个权限点及其严格权限矩阵、演示账号。
/// 可幂等重复执行。
/// </summary>
public sealed class DataSeeder
{
    private readonly IDbContextFactory<FlowAtelierDbContext> _dbFactory;

    public DataSeeder(IDbContextFactory<FlowAtelierDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public void Seed()
    {
        using FlowAtelierDbContext db = _dbFactory.CreateDbContext();
        db.Database.EnsureCreated();

        // 1. 三类内置角色（不得增减、不得改名）
        if (!db.Roles.Any())
        {
            db.Roles.AddRange(
                new RoleEntity { Id = BuiltInRoles.GuestId, Name = BuiltInRoles.Guest, Description = "持有效分享链接的匿名访客，仅可只读查看被分享的图", IsBuiltIn = true },
                new RoleEntity { Id = BuiltInRoles.UserId, Name = BuiltInRoles.User, Description = "登录后的普通注册用户，可管理自己拥有或被授予编辑权的图", IsBuiltIn = true },
                new RoleEntity { Id = BuiltInRoles.AdminId, Name = BuiltInRoles.Admin, Description = "系统管理员，负责用户/角色/日志与全站元数据审计（不含查看他人图内容）", IsBuiltIn = true }
            );
            db.SaveChanges();
        }

        // 2. 11 个标准权限点
        if (!db.Permissions.Any())
        {
            foreach (var (code, desc) in PermissionCodes.All)
            {
                db.Permissions.Add(new PermissionEntity { Code = code, Description = desc });
            }
            db.SaveChanges();
        }

        // 3. 严格按题目权限矩阵初始化 Role-Permission（留空处绝不填满）
        if (!db.RolePermissions.Any())
        {
            Dictionary<string, Guid> permMap = db.Permissions.ToDictionary(p => p.Code, p => p.Id);

            void Grant(Guid roleId, params string[] codes)
            {
                foreach (string code in codes)
                    db.RolePermissions.Add(new RolePermissionEntity { RoleId = roleId, PermissionId = permMap[code] });
            }

            Grant(BuiltInRoles.GuestId,
                PermissionCodes.DiagramViewShared);

            Grant(BuiltInRoles.UserId,
                PermissionCodes.DiagramCreate,
                PermissionCodes.DiagramEditOwn,
                PermissionCodes.DiagramDeleteOwn,
                PermissionCodes.DiagramShare,
                PermissionCodes.DiagramTransfer,
                PermissionCodes.DiagramRestore,
                PermissionCodes.DiagramEditShared);

            Grant(BuiltInRoles.AdminId,
                PermissionCodes.DiagramCreate,
                PermissionCodes.DiagramEditOwn,
                PermissionCodes.DiagramDeleteOwn,
                PermissionCodes.AdminUserManage,
                PermissionCodes.AdminMetadataView,
                PermissionCodes.AdminLogView);

            db.SaveChanges();
        }

        // 4. 初始演示用户（密码经 BCrypt 加盐哈希存储，T5）
        if (!db.Users.Any())
        {
            UserEntity admin = new()
            {
                UserName = "admin",
                DisplayName = "系统管理员",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Enabled = true
            };
            UserEntity alice = new()
            {
                UserName = "alice",
                DisplayName = "朱逸朗",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                Enabled = true
            };
            UserEntity bob = new()
            {
                UserName = "bob",
                DisplayName = "李明",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                Enabled = true
            };

            db.Users.AddRange(admin, alice, bob);
            db.SaveChanges();

            db.UserRoles.AddRange(
                new UserRoleEntity { UserId = admin.Id, RoleId = BuiltInRoles.AdminId },
                new UserRoleEntity { UserId = alice.Id, RoleId = BuiltInRoles.UserId },
                new UserRoleEntity { UserId = bob.Id, RoleId = BuiltInRoles.UserId }
            );
            db.SaveChanges();
        }
    }
}
