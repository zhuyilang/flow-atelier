using Identity.Principals;

namespace Identity.Stores
{
    /// <summary>
    /// 用户仓库（UserStore）的抽象。
    /// </summary>
    /// <remarks>
    /// 接口定义在「使用方」（本类库），实现在「被使用方」（UserStore 项目），
    /// 这就是课件 §三 讲的依赖转置：认证授权模块不依赖任何具体存储方式，
    /// 从 JSON 换成数据库或远程接口时，本类库一行都不用改。
    /// <para>
    /// 注意：查无此人时返回 null，不返回「匿名主体」。
    /// 「失败」是一个事实，用 null 表达最省事；造一个假的匿名主体，反而要在每处判断它是不是那个假的。
    /// </para>
    /// <para>
    /// ⚠️ 下面两个方法职责不同，**不要合并成一个**：
    /// <list type="bullet">
    /// <item><see cref="GetUser(string)"/> 只回答「这个账号是谁」—— 查询、删除、日志都用它，不需要密码；</item>
    /// <item><see cref="ValidateUser(string, string)"/> 只回答「账号密码对得上吗」—— 只有登录用它。</item>
    /// </list>
    /// 合成一个 <c>GetUser(账号, 密码)</c> 看着省事，代价是「查用户」也得索要密码，
    /// 于是密码被迫出现在 URL、日志、页面参数里 —— 等于把一个安全问题写进了签名。
    /// </para>
    /// </remarks>
    public interface IUserStore
    {
        /// <summary>
        /// 按账号取用户。
        /// </summary>
        /// <param name="userName">账号（本例即主体的 RealName）。</param>
        /// <returns>匹配的用户主体；账号不存在时返回 <c>null</c>。</returns>
        IUserPrincipal? GetUser(string userName);

        /// <summary>
        /// 校验「账号 + 密码」，仅供登录流程使用。
        /// </summary>
        /// <param name="userName">账号。</param>
        /// <param name="password">待校验的密码。</param>
        /// <returns>校验通过返回该用户主体；账号不存在或密码错误返回 <c>null</c>。</returns>
        /// <remarks>
        /// 通过后直接交出主体，是为了让登录只查一次仓库；
        /// 若返回 <c>bool</c>，调用方拿到 true 还得再 <see cref="GetUser(string)"/> 一次。
        /// </remarks>
        IUserPrincipal? ValidateUser(string userName, string password);
    }
}
