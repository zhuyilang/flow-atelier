namespace Identity.Principals
{
    /// <summary>
    /// 用户主体（UserPrincipal）：已经通过身份验证的用户，在系统中被视为可信对象。
    /// 对应课件 2.3「用户主体的基本结构」，最小结构为 主体编号 + 名称。
    /// </summary>
    public interface IUserPrincipal
    {
        /// <summary>主体编号，对应仓库中的主键。</summary>
        Guid ID { get; }

        /// <summary>名称，用于显示。本例直接使用真名。</summary>
        string RealName { get; }

    }
}
