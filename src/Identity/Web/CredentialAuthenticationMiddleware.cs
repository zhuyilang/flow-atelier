using Identity.Credentials;
using Microsoft.AspNetCore.Http;

namespace Identity.Web
{
    /// <summary>
    /// 认证中间件：凭据 → 当前用户。对应 ASP.NET Core 的 <c>UseAuthentication()</c>。
    /// </summary>
    /// <remarks>
    /// 写中间件类的三条约定：
    /// <list type="number">
    /// <item>方法名必须是 <c>Invoke</c> 或 <c>InvokeAsync</c>；</item>
    /// <item>构造函数第一个参数是 <see cref="RequestDelegate"/> next；</item>
    /// <item>依赖走构造函数注入 —— 这里要的是凭据管理器。</item>
    /// </list>
    /// <para>
    /// ⚠️ 框架找不到 <c>Invoke</c> 方法时**不会报错**，中间件只是静默不执行。
    /// 这个坑要提前跟学生讲：编译过了、跑起来没效果，最难查。
    /// </para>
    /// <para>
    /// 凭据**从 QueryString 取**（<c>?token=…</c>）：课堂上只要浏览器，
    /// 把地址一拼就能逐个演示，不必装 curl / Postman，也不用开 F12 翻 Cookie。
    /// </para>
    /// <para>
    /// 解析成功的主体放进 <c>HttpContext.Features</c>：后面的环节直接取，不必再查一次；
    /// 业务代码要「当前用户」，<c>HttpContext.Features.Get&lt;IUserPrincipal&gt;()</c> 即可。
    /// <para>
    /// 凭据**不进 Features**：它本来就在地址栏里，谁要谁去读（授权中间件就是这么做的）。
    /// 主体说的是"这个人是谁"，凭据说的是"这次凭什么证明"，两件事别混。
    /// </para>
    /// </para>
    /// </remarks>
    public sealed class CredentialAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly CredentialManager _credentialManager;

        public CredentialAuthenticationMiddleware(RequestDelegate next, CredentialManager credentialManager)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _credentialManager = credentialManager ?? throw new ArgumentNullException(nameof(credentialManager));
        }

        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // ── 先看这个端点让不让匿名进 ──
            //
            // 登录接口标了 [AllowAnonymous]（最小 API 是 .AllowAnonymous()），
            // 它必须不查凭据就放过去 —— 否则就是"必须先登录才能登录"。
            //
            // 和 RequirePermissionAttribute 一样，这是**端点元数据**：
            // 端点怎么写的（Controller 还是 MapGet）不影响这里，只影响谁把特性塞进去。
            if (context.GetEndpoint()?.Metadata.GetMetadata<AllowAnonymousAttribute>() is not null)
            {
                await _next(context);
                return;
            }

            string? credential = ReadCredential(context);

            if (!string.IsNullOrWhiteSpace(credential))
            {
                Certification? certification = _credentialManager.GetCertification(credential);

                if (certification is not null)
                {
                    // 认出来了：把"这个人"挂到 Features 上。
                    //
                    // 为什么是 Features 不是 Items：
                    //     Items 是个什么都能塞的字典，键写错就静默拿到 null；
                    //     Features 按**接口**取，读代码的人一眼看出"这里依赖当前用户"。
                    //     而且当前用户是一项**能力**，不是一袋数据。
                    context.Features.Set(certification.Subject);
                }
            }

            // await next()：把控制权交给下一环，回来还能接着写（这里没有收尾逻辑，位置先留着）。
            await _next(context);
        }

        private static string? ReadCredential(HttpContext context)
        {
            string? authorization = context.Request.Headers.Authorization.ToString();

            if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                string token = authorization["Bearer ".Length..].Trim();
                if (!string.IsNullOrWhiteSpace(token))
                    return token;
            }

            string queryToken = context.Request.Query[IdentityKeys.CredentialQuery].ToString();
            return string.IsNullOrWhiteSpace(queryToken) ? null : queryToken;
        }
    }
}
