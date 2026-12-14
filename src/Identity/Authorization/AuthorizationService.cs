using Identity.Credentials;
using Identity.Principals;

namespace Identity.Authorization
{
    /// <summary>
    /// 授权服务（AuthorizationService）：判断「这个凭据背后的人，能不能做这件事」。
    /// </summary>
    /// <remarks>
    /// 结构完全照 RBAC0 走，只是**只实现流程、不实现数据**：
    /// <code>
    /// 凭据（会话）─▶ 主体 ──IUserRoleSource.GetRoles()──▶ 角色           （UA）
    ///                                                    │
    ///                                     IRolePermissionSource.GetPermissions()  （PA）
    ///                                                    ▼
    ///                                                  权限并集 ──▶ 与本次要求比对
    /// </code>
    /// <para>
    /// 教学口径（2026-11-02 定）：**不建 Role / Permission 表，不给 UA / PA 的实现**。
    /// 两个接口故意留空，学生把它们填上，就是一个完整的 RBAC0；
    /// 基座替他们填了，反而等于把 OOD 课的作业答案发下去。
    /// </para>
    /// <para>
    /// 为什么不把角色缓存进证书声明（课件 5.2 第 5 步）：缓存一旦引入，就要处理
    /// 「改角色后旧缓存何时失效」，那是另一个坑。本基座选择每次现算，慢一点但不会错。
    /// </para>
    /// </remarks>
    public sealed class AuthorizationService
    {
        private readonly CredentialManager _credentialManager;
        private readonly IUserRoleSource _userRoleSource;
        private readonly IRolePermissionSource _rolePermissionSource;

        public AuthorizationService(
            CredentialManager credentialManager,
            IUserRoleSource userRoleSource,
            IRolePermissionSource rolePermissionSource)
        {
            _credentialManager = credentialManager ?? throw new ArgumentNullException(nameof(credentialManager));
            _userRoleSource = userRoleSource ?? throw new ArgumentNullException(nameof(userRoleSource));
            _rolePermissionSource = rolePermissionSource ?? throw new ArgumentNullException(nameof(rolePermissionSource));
        }

        /// <summary>
        /// 角色维度的判定：主体至少具备 <paramref name="requiredRoles"/> 中的**一个**角色即放行。
        /// 课堂先讲这一层，它最直观。
        /// </summary>
        /// <exception cref="ArgumentException">没有指定任何角色。</exception>
        public AuthorizationResult AuthorizeRole(string credential, params string[] requiredRoles)
        {
            IReadOnlyCollection<string> required = Normalize(requiredRoles, nameof(requiredRoles));

            if (!TryResolve(credential, out IUserPrincipal? principal, out IReadOnlyCollection<string> roles))
                return AuthorizationResult.Denied(null, required, [], [], [], "凭据无效或已过期。");

            bool allowed = required.Any(role => roles.Contains(role, StringComparer.OrdinalIgnoreCase));

            return allowed
                ? AuthorizationResult.Allowed(principal!, required, [], roles, [])
                : AuthorizationResult.Denied(principal, required, [], roles, [], $"缺少所需角色：{string.Join(" / ", required)}。");
        }

        /// <summary>
        /// 权限维度的判定（RBAC0 标准路径）：主体 → 角色 → 权限并集 → 与本次要求比对，任一命中即放行。
        /// </summary>
        /// <exception cref="ArgumentException">没有指定任何权限。</exception>
        public AuthorizationResult Authorize(string credential, params string[] requiredPermissions)
        {
            IReadOnlyCollection<string> required = Normalize(requiredPermissions, nameof(requiredPermissions));

            if (!TryResolve(credential, out IUserPrincipal? principal, out IReadOnlyCollection<string> roles))
                return AuthorizationResult.Denied(null, [], required, [], [], "凭据无效或已过期。");

            IReadOnlyCollection<string> permissions = _rolePermissionSource.GetPermissions(roles) ?? [];

            bool allowed = required.Any(permission => permissions.Contains(permission, StringComparer.OrdinalIgnoreCase));

            return allowed
                ? AuthorizationResult.Allowed(principal!, [], required, roles, permissions)
                : AuthorizationResult.Denied(principal, [], required, roles, permissions,
                    $"缺少所需权限：{string.Join(" / ", required)}。");
        }

        /// <summary>
        /// 权限维度的判定（主体已在手）：认证关已经把「你是谁」挂好了，这里拿这个主体直接查角色、算权限。
        /// </summary>
        /// <remarks>
        /// 和上面那个吃凭据的重载比，这条路**不回头读凭据**。凭据是认证关的事：
        /// 它出现在地址栏，只在「凭据 → 主体」那一步被看一眼，看完就该忘掉。
        /// <para>
        /// 授权关要是自己去地址栏再捞一遍，等于绕过认证层重新认一次人 ——
        /// 前面那一关白认了，而且两关各算各的，迟早对不上（一边说认得、一边说凭据无效）。
        /// 分层的意义就是**每一层只消费上一层的产出**，不回头翻原料。
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentException">没有指定任何权限。</exception>
        public AuthorizationResult Authorize(IUserPrincipal principal, params string[] requiredPermissions)
        {
            ArgumentNullException.ThrowIfNull(principal);

            IReadOnlyCollection<string> required = Normalize(requiredPermissions, nameof(requiredPermissions));

            IReadOnlyCollection<string> roles = _userRoleSource.GetRoles(principal.ID) ?? [];
            IReadOnlyCollection<string> permissions = GetPermissions(roles);

            bool allowed = required.Any(permission => permissions.Contains(permission, StringComparer.OrdinalIgnoreCase));

            return allowed
                ? AuthorizationResult.Allowed(principal, [], required, roles, permissions)
                : AuthorizationResult.Denied(principal, [], required, roles, permissions,
                    $"缺少所需权限：{string.Join(" / ", required)}。");
        }

        /// <summary>按当前 UA/PA 数据源返回主体此刻拥有的有效权限码。</summary>
        public IReadOnlyCollection<string> GetPermissions(IUserPrincipal principal)
        {
            ArgumentNullException.ThrowIfNull(principal);
            IReadOnlyCollection<string> roles = _userRoleSource.GetRoles(principal.ID) ?? [];
            return GetPermissions(roles);
        }

        private IReadOnlyCollection<string> GetPermissions(IEnumerable<string> roles)
        {
            IReadOnlyCollection<string> permissions = _rolePermissionSource.GetPermissions(roles) ?? [];
            return permissions
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(permission => permission, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>凭据 → 主体 → 角色。</summary>
        private bool TryResolve(
            string credential,
            out IUserPrincipal? principal,
            out IReadOnlyCollection<string> roles)
        {
            principal = null;
            roles = [];

            Certification? certification = _credentialManager.GetCertification(credential);

            if (certification is null)
                return false;

            principal = certification.Subject;
            roles = _userRoleSource.GetRoles(principal.ID) ?? [];

            return true;
        }

        private static IReadOnlyCollection<string> Normalize(string[] values, string parameterName)
        {
            if (values is null || values.Length == 0)
                throw new ArgumentException("必须指定至少一项；不做任何要求的「授权」等于没授权。", parameterName);

            string[] normalized = values
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (normalized.Length == 0)
                throw new ArgumentException("指定的项目全是空白字符。", parameterName);

            return normalized;
        }
    }
}
