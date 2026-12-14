namespace Identity.Authorization
{
    /// <summary>
    /// RBAC0 的 **PA（Permission-Assignment，权限-角色分配）**：一个角色能干什么。
    /// </summary>
    /// <remarks>
    /// ⚠️ 同样是**只给形状，不给实现**：角色有哪些权限、权限怎么命名、存在哪里，都由学生决定。
    /// <para>
    /// 注意入参是**一组**角色而不是一个：用户可能同时属于多个角色，
    /// RBAC0 规定最终权限是各角色权限的**并集**。并集这件事由实现方做，本基座只负责调用。
    /// </para>
    /// </remarks>
    public interface IRolePermissionSource
    {
        /// <summary>
        /// 取这组角色合起来拥有的权限名。
        /// </summary>
        /// <param name="roles">角色名集合（来自 <see cref="IUserRoleSource"/>）。</param>
        /// <returns>权限名集合，应为各角色权限的并集。没有权限时返回空集合。</returns>
        IReadOnlyCollection<string> GetPermissions(IEnumerable<string> roles);
    }
}
