namespace Identity.Authorization
{
    /// <summary>
    /// RBAC0 的 **UA（User-Assignment，用户-角色分配）**：一个用户身兼哪些角色。
    /// </summary>
    /// <remarks>
    /// ⚠️ **本基座只给形状，不给实现。**
    /// 角色存在哪里（JSON 的一个字段？一张表？还是从企业目录同步？）、怎么分配，
    /// 正是学生要自己完成的那一半 —— 基座替他们做了，这门课的作业就没得做了。
    /// <para>
    /// 为什么是接口而不是给用户加一个 Roles 字段：RBAC0 里「用户与角色」是一条**关系**，
    /// 不是用户的属性。关系可以换存储、可以一对多、可以被审计，属性不行。
    /// </para>
    /// </remarks>
    public interface IUserRoleSource
    {
        /// <summary>
        /// 取某个用户所拥有的角色名。
        /// </summary>
        /// <param name="userId">主体编号（即 <see cref="Principals.IUserPrincipal.ID"/>）。</param>
        /// <returns>角色名集合。没有角色时返回空集合，不要返回 <c>null</c>。</returns>
        IReadOnlyCollection<string> GetRoles(Guid userId);
    }
}
