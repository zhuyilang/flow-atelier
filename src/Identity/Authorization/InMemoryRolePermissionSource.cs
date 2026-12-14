using Identity.Demo;

namespace Identity.Authorization
{
    /// <summary>
    /// PA 的**内存实现**：角色 → 权限的映射，存在一个字典里。
    /// </summary>
    /// <remarks>
    /// 权限有三个，正好对应这门课的三个端点：
    /// <list type="bullet">
    /// <item><c>hello.read</c> 读 hello 内容；</item>
    /// <item><c>hello.render.color</c> 按彩色方式渲染；</item>
    /// <item><c>hello.render.raw</c> 原样不转义渲染 —— 有 XSS 风险，只给管理员。</item>
    /// </list>
    /// 角色三个：<c>admin</c> 全给，<c>teacher</c> 给前两个，<c>student</c> 只给读。
    /// <para>
    /// ⚠️ 权限名描述"**能做什么**"，不描述"在哪个地址"。
    /// 地址会变（换前缀、拆接口），权限名不该跟着变；而且同一个权限常被多个地址共用。
    /// </para>
    /// <para>
    /// ⚠️ 表里的内容不存在静态字段里 —— 它由 <c>EnsureCreate()</c> 播种
    /// （见 <see cref="EnsureDemoPermissions"/>）。这和演示账号、演示角色保持一致：
    /// **所有演示数据都从一个入口进来**，学生只要记住一句 <c>app.Services.EnsureCreate()</c>。
    /// </para>
    /// <para>
    /// 📌 真实项目里这张表在数据库：权限要能分配、能撤销、能审计。
    /// 这里的 <see cref="Grant"/> 只够上课当场加两条数据。
    /// </para>
    /// </remarks>
    public sealed class InMemoryRolePermissionSource : IRolePermissionSource
    {
        /// <summary>读 hello 内容。</summary>
        public const string HelloRead = "hello.read";

        /// <summary>按彩色方式渲染 hello。</summary>
        public const string HelloRenderColor = "hello.render.color";

        /// <summary>原样不转义渲染 hello。⚠️ 有 XSS 风险，只给管理员。</summary>
        public const string HelloRenderRaw = "hello.render.raw";

        private readonly Dictionary<string, string[]> _map = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _gate = new();

        /// <summary>
        /// 给某个角色授予权限（**覆盖式**：同一个角色再授一次，旧的就没了）。
        /// </summary>
        /// <param name="role">角色名。</param>
        /// <param name="permissions">这个角色拥有的权限名。</param>
        public void Grant(string role, params string[] permissions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);

            lock (_gate)
            {
                _map[role] = permissions ?? [];
            }
        }

        /// <summary>取这组角色合起来拥有的权限（各角色并集，已去重）。</summary>
        public IReadOnlyCollection<string> GetPermissions(IEnumerable<string> roles)
        {
            if (roles is null)
                return [];

            lock (_gate)
            {
                return roles
                    .SelectMany(role => _map.TryGetValue(role, out string[]? granted) ? granted : Array.Empty<string>())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }

        /// <summary>
        /// 写入演示角色的权限。由 <c>EnsureCreate()</c> 调用，业务代码不要直接调。
        /// </summary>
        /// <remarks>
        /// 三个角色的权限**逐个写全**，不做任何继承或通配 ——
        /// admin 有 <c>hello.render.raw</c>，不代表它自动拥有 <c>hello.read</c>。
        /// 权限就是一个字符串，认识它的只有比对那一步。
        /// </remarks>
        internal void EnsureDemoPermissions()
        {
            Grant(DemoRoles.Admin, HelloRead, HelloRenderColor, HelloRenderRaw);
            Grant(DemoRoles.Teacher, HelloRead, HelloRenderColor);
            Grant(DemoRoles.Student, HelloRead);
        }
    }
}
