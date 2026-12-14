using Identity.Principals;

namespace Identity.Authorization
{
    /// <summary>
    /// 授权结果（AuthorizationResult）：这次「能不能做这件事」的结论。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="Credentials.AuthenticateResult"/> 一样：只读、能隐式转 <c>bool</c>。
    /// 但多带一个 <see cref="Reason"/> —— 认证失败没什么好解释的（密码错了就是错了，说多了反而帮人试探），
    /// 授权失败却要能写进日志、能返给前端一个说得清的理由。
    /// </remarks>
    public sealed class AuthorizationResult
    {
        private AuthorizationResult(
            bool succeeded,
            IUserPrincipal? principal,
            IReadOnlyCollection<string> requiredRoles,
            IReadOnlyCollection<string> requiredPermissions,
            IReadOnlyCollection<string> grantedRoles,
            IReadOnlyCollection<string> grantedPermissions,
            string reason)
        {
            Succeeded = succeeded;
            Principal = principal;
            RequiredRoles = requiredRoles;
            RequiredPermissions = requiredPermissions;
            GrantedRoles = grantedRoles;
            GrantedPermissions = grantedPermissions;
            Reason = reason;
        }

        /// <summary>是否放行。</summary>
        public bool Succeeded { get; }

        /// <summary>发起本次请求的主体；凭据无效时为 <c>null</c>。</summary>
        public IUserPrincipal? Principal { get; }

        /// <summary>本次要求的角色（走角色判定时才有值）。</summary>
        public IReadOnlyCollection<string> RequiredRoles { get; }

        /// <summary>本次要求的权限（走权限判定时才有值）。</summary>
        public IReadOnlyCollection<string> RequiredPermissions { get; }

        /// <summary>主体实际拥有的角色（来自 UA）。</summary>
        public IReadOnlyCollection<string> GrantedRoles { get; }

        /// <summary>角色展开后的权限并集（来自 PA）。</summary>
        public IReadOnlyCollection<string> GrantedPermissions { get; }

        /// <summary>结论说明。放行时为「OK」，拒绝时说明原因。</summary>
        public string Reason { get; }

        /// <summary>放行。</summary>
        public static AuthorizationResult Allowed(
            IUserPrincipal principal,
            IReadOnlyCollection<string> requiredRoles,
            IReadOnlyCollection<string> requiredPermissions,
            IReadOnlyCollection<string> grantedRoles,
            IReadOnlyCollection<string> grantedPermissions)
            => new(true, principal, requiredRoles, requiredPermissions, grantedRoles, grantedPermissions, "OK");

        /// <summary>拒绝。</summary>
        public static AuthorizationResult Denied(
            IUserPrincipal? principal,
            IReadOnlyCollection<string> requiredRoles,
            IReadOnlyCollection<string> requiredPermissions,
            IReadOnlyCollection<string> grantedRoles,
            IReadOnlyCollection<string> grantedPermissions,
            string reason)
            => new(false, principal, requiredRoles, requiredPermissions, grantedRoles, grantedPermissions, reason);

        /// <summary>隐式转换为 bool：<c>if (result)</c> 等价于 <c>if (result.Succeeded)</c>。</summary>
        public static implicit operator bool(AuthorizationResult? result) => result is not null && result.Succeeded;
    }
}
