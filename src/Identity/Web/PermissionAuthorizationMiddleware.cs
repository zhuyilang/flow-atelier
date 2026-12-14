using Identity.Authorization;
using Identity.Principals;
using Microsoft.AspNetCore.Http;

namespace Identity.Web
{
    /// <summary>
    /// 判权中间件：当前用户 → 能不能做。对应 ASP.NET Core 的 <c>UseAuthorization()</c>。
    /// </summary>
    /// <remarks>
    /// 两种失败必须分开，这是学生最容易含糊的地方：
    /// <list type="bullet">
    /// <item><b>401</b>：不知道你是谁（没带凭据 / 凭据已过期）—— 请先去登录；</item>
    /// <item><b>403</b>：知道你是谁，但你没这个权限 —— 再登录也没用。</item>
    /// </list>
    /// <para>
    /// 管道必须**先认证后判权**：判权得先知道「你是谁」，否则只能判「谁都不是」。
    /// </para>
    /// <para>
    /// 它**不关心端点是怎么写出来的**：只问一句「这个端点有没有声明权限要求」。
    /// 最小 API 用 <c>.RequirePermission(...)</c> 挂、控制器用 <c>[RequirePermission(...)]</c> 挂，
    /// 落到端点上都是同一个 <see cref="RequirePermissionAttribute"/> —— 中间件一处判定，两处通吃。
    /// 所以判权逻辑不会因为「有人改用控制器写接口」就多出一份。
    /// </para>
    /// </remarks>
    public sealed class PermissionAuthorizationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly AuthorizationService _authorizationService;

        public PermissionAuthorizationMiddleware(RequestDelegate next, AuthorizationService authorizationService)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        }

        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // ── 匿名端点：不判权限 ──
            //
            // 标了 [AllowAnonymous] 的端点连身份都不要求，再判权限就自相矛盾了
            // （判权的前提是"知道你是谁"）。所以这一关也跟着放行。
            //
            // ⚠️ 这**不是**"安全漏洞的补丁"，而是语义上必须一致：
            //    认证关说"这里不用身份"，授权关就不该问"他能不能"。
            if (context.GetEndpoint()?.Metadata.GetMetadata<AllowAnonymousAttribute>() is not null)
            {
                await _next(context);
                return;
            }

            // 端点上没标要求 → 放行。登录、注销、查当前用户、健康检查都属于这一类。
            // GetMetadata 只看「端点」，不管这个端点是 app.MapGet 写的还是 Controller 里长出来的。
            RequirePermissionAttribute? requirement =
                context.GetEndpoint()?.Metadata.GetMetadata<RequirePermissionAttribute>();

            if (requirement is null)
            {
                await _next(context);
                return;
            }

            // 当前用户：认证中间件挂上去的。没有，就是"没认出来" —— 没带凭据、凭据无效、已过期，
            // 三种情况在认证那一关都表现为"没挂主体"，所以这里只看一样东西就够了。
            IUserPrincipal? principal = context.Features.Get<IUserPrincipal>();

            if (principal is null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    code = "AUTH_REQUIRED",
                    message = "未登录，或凭据无效/已过期。",
                    traceId = context.TraceIdentifier
                });
                return;   // 不调 next：管道到这里断掉（记住：return 断不了管道，不调 next 才能）
            }

            // 判权**不要凭据**：主体已经在手，直接问"他能做这件事吗"。
            // 授权关不碰地址栏 —— 凭据是认证关的事，它读过一次就够了，这里再读一遍等于两关各算各的。
            AuthorizationResult result = _authorizationService.Authorize(principal, requirement.Permissions);

            if (!result)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    code = "FORBIDDEN",
                    message = "没有权限执行此操作。",
                    traceId = context.TraceIdentifier
                });
                return;
            }

            await _next(context);
        }
    }
}
