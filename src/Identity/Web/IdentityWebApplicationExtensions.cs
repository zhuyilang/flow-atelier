using Identity.Web;

namespace Microsoft.AspNetCore.Builder
{
    /// <summary>
    /// 把两个中间件挂到管道上的扩展方法。
    /// </summary>
    /// <remarks>
    /// 命名刻意避开 ASP.NET Core 自带的 <c>UseAuthentication()</c> / <c>UseAuthorization()</c>：
    /// 那两个会去用官方的认证授权体系（`AuthenticationHandler` / `AuthorizationPolicy`），
    /// 与本课的凭据体系不是一套。同名会造成两种后果 —— 要么编译冲突，要么学生以为是一回事。
    /// <para>
    /// 放在 <c>Microsoft.AspNetCore.Builder</c> 命名空间下，是为了使用方只要写了
    /// <c>using Microsoft.AspNetCore.Builder;</c>（Web 项目默认就有）就能直接 <c>app.UseCredentialAuthentication()</c>，
    /// 不必额外引命名空间。
    /// </para>
    /// </remarks>
    public static class IdentityWebApplicationExtensions
    {
        /// <summary>
        /// 挂上认证中间件：把请求头上的凭据换成当前用户，放进 <c>HttpContext.Features</c>。
        /// 对应 ASP.NET Core 的 <c>UseAuthentication()</c>。
        /// </summary>
        /// <remarks>必须放在 <see cref="UseCredentialAuthorization"/> 之前 —— 判权得先知道「你是谁」。</remarks>
        public static IApplicationBuilder UseCredentialAuthentication(this IApplicationBuilder app)
        {
            ArgumentNullException.ThrowIfNull(app);
            return app.UseMiddleware<CredentialAuthenticationMiddleware>();
        }

        /// <summary>
        /// 挂上判权中间件：读端点上的 <see cref="RequirePermissionAttribute"/>，不够就回 401 / 403。
        /// 对应 ASP.NET Core 的 <c>UseAuthorization()</c>。
        /// </summary>
        /// <remarks>
        /// 最小 API 与控制器走的是同一个中间件：端点用哪种方式写，判权都不变。
        /// 所以这一行在两个版本里都留着，谁也不用再写一遍判权。
        /// </remarks>
        public static IApplicationBuilder UseCredentialAuthorization(this IApplicationBuilder app)
        {
            ArgumentNullException.ThrowIfNull(app);
            return app.UseMiddleware<PermissionAuthorizationMiddleware>();
        }
    }
}
