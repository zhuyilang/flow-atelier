# 后端 RBAC0 类实现与接口权限控制机制（答辩速查）

## 1. 整体分层与依赖关系

本项目将实验六的 `Identity` 类库**原样复用**在 `src/Identity/` 中，业务服务端 `src/FlowAtelier.Server/` 通过依赖倒置（DIP）接入三个存储接口，实现 MySQL 持久化与三道安全校验（T6 / T7）：

```
HTTP 请求
  ↓
[1] CredentialAuthenticationMiddleware（认证中间件）
    读取 Authorization: Bearer <token> 或 ?token=
    → CredentialManager.GetCertification(token)
    → 有效则将 IUserPrincipal 挂载至 HttpContext.Features
  ↓
[2] PermissionAuthorizationMiddleware（判权中间件 — T6 第一道校验：端点级）
    读取端点元数据 [AllowAnonymous] / [RequirePermission(...)]
    → 无 IUserPrincipal 返回 401
    → 调用 AuthorizationService.Authorize(principal, requirement.Permissions)
       ↳ DbUserRoleSource.GetRoles(userId)            (UA: user_roles 表)
       ↳ DbRolePermissionSource.GetPermissions(roles) (PA: role_permissions 表)
    → 未命中任何权限点返回 403
  ↓
[3] Controller → Service（业务层 — T6 第二道校验：资源归属级）
    方法体内校验 OwnerId == currentUserId 或 Collaborators 表中的 Edit/View 身份
    → 即使管理员（Admin）也无法绕过此校验读取他人私有图内容
  ↓
[4] 匿名分享端点 GET /api/public/share/{token}（T7 第三道校验）
    标有 [AllowAnonymous] 跳过登录认证，但在 ShareService.ViewByShareTokenAsync 中
    严格执行三项校验：Token 存在有效 + 未过期 + 未撤销（且禁用 HTTP 缓存）
```

## 2. 关键类与文件位置索引

| 职责 | 类名 | 文件路径 |
|---|---|---|
| 凭据签发与内存管理（登出即失效 T5） | `CredentialManager`、`AuthenticationService` | `src/Identity/Credentials/CredentialManager.cs`、`src/Identity/Services/AuthenticationService.cs` |
| 认证中间件（Token → `IUserPrincipal`） | `CredentialAuthenticationMiddleware` | `src/Identity/Web/CredentialAuthenticationMiddleware.cs` |
| 端点权限声明特性 | `RequirePermissionAttribute`、`AllowAnonymousAttribute` | `src/Identity/Web/RequirePermissionAttribute.cs` |
| 判权中间件（401 / 403 拦截） | `PermissionAuthorizationMiddleware` | `src/Identity/Web/PermissionAuthorizationMiddleware.cs` |
| RBAC0 判权引擎 | `AuthorizationService` | `src/Identity/Authorization/AuthorizationService.cs` |
| MySQL 用户/角色/权限数据源适配 | `DbUserStore`、`DbUserRoleSource`、`DbRolePermissionSource` | `src/FlowAtelier.Server/Infrastructure/DbIdentityStores.cs` |
| 三类角色与 11 个权限点种子 | `DataSeeder`、`BuiltInRoles`、`PermissionCodes` | `src/FlowAtelier.Server/Infrastructure/DataSeeder.cs`、`Domain/Constants.cs` |
| 资源归属校验（第二道校验） | `DiagramService.ResolveAccessRole` / `EnsureCanEdit` / `EnsureOwner` | `src/FlowAtelier.Server/Services/DiagramService.cs` |
| 匿名分享三项校验（第三道校验） | `ShareService.ViewByShareTokenAsync` | `src/FlowAtelier.Server/Services/ShareService.cs` |
