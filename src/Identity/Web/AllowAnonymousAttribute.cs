using Microsoft.AspNetCore.Builder;

namespace Identity.Web
{
    /// <summary>
    /// 允许匿名访问：标上它的端点，认证中间件**不要求凭据**，直接放行。
    /// </summary>
    /// <remarks>
    /// 为什么需要这个东西：登录接口本身就处在"还没有凭据"的状态。
    /// 认证中间件要是也要求它带凭据，就成了"必须先登录才能登录"的死循环。
    /// <para>
    /// 解法不是把登录接口挪到中间件外面（挪不动，端点永远在管道末端），
    /// 而是**在中间件里给它开一个口子** —— 这个特性就是那个口子的开关。
    /// ASP.NET Core 自带的 <c>[AllowAnonymous]</c> 做的是同一件事。
    /// </para>
    /// <para>
    /// 一种声明，两处可挂（和 <see cref="RequirePermissionAttribute"/> 一样）：
    /// <code>
    /// // ① 最小 API —— 直接塞进端点元数据
    /// app.MapGet("/login", ...)
    ///    .WithMetadata(new AllowAnonymousAttribute());
    ///
    /// // ② 控制器 —— 贴在方法或类上
    /// [AllowAnonymous]
    /// public IActionResult Login() { ... }
    /// </code>
    /// 落到端点上都是同一个 <c>AllowAnonymousAttribute</c>，中间件只认它。
    /// </para>
    /// <para>
    /// ⚠️ 这里**故意不提供** <c>.AllowAnonymous()</c> 这个扩展方法：
    /// ASP.NET Core 自带一个同名的，它挂的是官方那个特性，不是这个 —— 两个一起用会打架。
    /// 而 <c>.WithMetadata(...)</c> 把"到底塞了什么进去"摆在明面上，比包装一层更好懂。
    /// </para>
    /// <para>
    /// ⚠️ 它**只影响认证**，不解除授权。一个端点既标 <see cref="AllowAnonymousAttribute"/>
    /// 又标 <see cref="RequirePermissionAttribute"/>，结果是"不查你是谁，但照样查你能不能"——
    /// 而"能不能"本来就要先知道"你是谁"，所以这种组合必然 401。别这么写。
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class AllowAnonymousAttribute : Attribute
    {
    }
}
