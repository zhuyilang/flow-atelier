using Microsoft.AspNetCore.Builder;

namespace Identity.Web
{
    /// <summary>
    /// 权限要求：声明「进这个端点需要什么权限」，判权中间件照此放行或拦下。
    /// </summary>
    /// <remarks>
    /// 它同时是一个 <see cref="Attribute"/> 和一份「端点元数据」—— 正因如此，**一种声明，两处可挂**：
    /// <code>
    /// // ① 最小 API：挂在端点上
    /// app.MapGet("/api/users/save", (HttpContext context) =&gt; { ... })
    ///    .RequirePermission(InMemoryRolePermissionSource.UserUpsert);
    ///
    /// // ② 控制器：挂在方法（或整个控制器）上
    /// [RequirePermission(InMemoryRolePermissionSource.UserDelete)]
    /// public IActionResult Delete() { ... }
    /// </code>
    /// 两条路最后都落到同一个 <see cref="PermissionAuthorizationMiddleware"/>、同一个
    /// <c>AuthorizationService.Authorize()</c>。**挂法可以有两种，判据只能有一处** ——
    /// 这正是本课要学生记住的：判权是管道的事，与「端点怎么写」无关。
    /// <para>
    /// 为什么写成元数据而不是在每个 Action 里写 <c>if (authz.Authorize(...))</c>：
    /// 检查散在各处时，漏写一个没人发现；写成声明后，**漏了就一眼看得见**（那一行没有）。
    /// </para>
    /// <para>
    /// ⚠️ 特性必须能被「端点」看见：控制器上的特性会被 MVC 复制进端点元数据，中间件才读得到。
    /// 所以它只能放在控制器类或 Action 方法上，放在别处编译得过、但没人执行。
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class RequirePermissionAttribute : Attribute
    {
        /// <summary>声明本端点需要哪些权限（任一命中即放行）。</summary>
        public RequirePermissionAttribute(params string[] permissions) => Permissions = permissions;

        /// <summary>本端点要求的权限名。</summary>
        public string[] Permissions { get; }
    }

    /// <summary>让最小 API 端点能写 <c>.RequirePermission("hello.render.raw")</c> 的扩展方法。</summary>
    /// <remarks>
    /// 它做的事只有一件：把 <see cref="RequirePermissionAttribute"/> 当作元数据挂到端点上。
    /// 也就是 —— 与控制器上那个特性**挂的是同一个东西**，只是方式不同。
    /// </remarks>
    public static class PermissionEndpointConventionExtensions
    {
        public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, params string[] permissions)
            where TBuilder : IEndpointConventionBuilder
        {
            builder.WithMetadata(new RequirePermissionAttribute(permissions));
            return builder;
        }
    }
}
