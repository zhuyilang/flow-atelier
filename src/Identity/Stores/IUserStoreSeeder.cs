namespace Identity.Stores
{
    /// <summary>
    /// 能自行准备演示数据的用户仓库。
    /// </summary>
    /// <remarks>
    /// 为什么要有这个接口：演示账号属于**存储模块**（它才知道用户存在哪、怎么建），
    /// 而 <c>EnsureCreate()</c> 住在**认证模块**（它不认识任何具体存储）。
    /// 两边要对接，就再依赖转置一次 —— 这正是实验 3 那个手法的重复使用。
    /// <para>
    /// 不是所有 <see cref="IUserStore"/> 都要实现它：数据库版本可以在迁移脚本里建演示数据。
    /// <c>EnsureCreate()</c> 取不到本接口时会安静跳过。
    /// </para>
    /// </remarks>
    public interface IUserStoreSeeder
    {
        /// <summary>确保演示账号存在；已存在则不动（可重复调用）。</summary>
        void EnsureDemoUsers();
    }
}
