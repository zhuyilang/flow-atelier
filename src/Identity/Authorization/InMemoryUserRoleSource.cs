namespace Identity.Authorization
{
    /// <summary>
    /// UA 的**内存实现**：一张「用户编号 → 角色」的表，进程退出就没了。
    /// </summary>
    /// <remarks>
    /// 课堂演示用：不用建表、不用建文件，<c>provider.EnsureCreate()</c> 一调，三个演示账号的角色就位。
    /// <para>
    /// ⚠️ 真实项目应当换成持久化实现：角色要能分配、能撤销、能审计。
    /// 这里的 <see cref="Assign"/> 只够上课当场加两条数据。
    /// </para>
    /// </remarks>
    public sealed class InMemoryUserRoleSource : IUserRoleSource
    {
        private readonly Dictionary<Guid, string[]> _roles = [];
        private readonly object _gate = new();

        /// <summary>给某个用户分配角色（覆盖式）。</summary>
        public void Assign(Guid userId, params string[] roles)
        {
            lock (_gate)
            {
                _roles[userId] = roles ?? [];
            }
        }

        /// <summary>取用户拥有的角色；没有就返回空集合。</summary>
        public IReadOnlyCollection<string> GetRoles(Guid userId)
        {
            lock (_gate)
            {
                return _roles.TryGetValue(userId, out string[]? roles) ? roles : [];
            }
        }

        /// <summary>
        /// 写入演示账号的角色。由 <c>EnsureCreate()</c> 调用，业务代码不要直接调。
        /// </summary>
        internal void EnsureDemoAssignments()
        {
            Assign(Demo.DemoAccounts.StudentId, Demo.DemoRoles.Student);
            Assign(Demo.DemoAccounts.TeacherId, Demo.DemoRoles.Teacher);
            Assign(Demo.DemoAccounts.AdminId, Demo.DemoRoles.Admin);
        }
    }
}
