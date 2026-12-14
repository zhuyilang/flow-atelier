using Identity.Principals;

namespace Identity.Credentials
{
    /// <summary>
    /// 身份验证结果（AuthenticateResult）：对应课件 2.5。
    /// 说明「这次用这把凭据，验出来了什么」。
    /// </summary>
    /// <remarks>
    /// 三条约定（课件 2.5 原文）：
    /// 1. 生成后不允许再改 —— 所有属性只读，改结果就是伪造结论；
    /// 2. 验证成功时带用户主体，失败时为 null；
    /// 3. 可隐式转换为 bool，便于写 <c>if (result)</c>。
    /// </remarks>
    public sealed class AuthenticateResult
    {
        public AuthenticateResult(IUserPrincipal? userPrincipal, string credential)
        {
            UserPrincipal = userPrincipal;
            Credential = credential ?? string.Empty;
        }

        /// <summary>验证是否成功。判定依据只有一个：有没有验出主体。</summary>
        public bool Succeeded => UserPrincipal is not null;

        /// <summary>用户主体：成功时为可信主体，失败时为 <c>null</c>。</summary>
        public IUserPrincipal? UserPrincipal { get; }

        /// <summary>本次验证所使用的凭据（原样带回，便于日志与排错）。</summary>
        public string Credential { get; }

        /// <summary>隐式转换为 bool：<c>if (result)</c> 等价于 <c>if (result.Succeeded)</c>。</summary>
        public static implicit operator bool(AuthenticateResult? result) => result is not null && result.Succeeded;
    }
}
