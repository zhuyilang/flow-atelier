using Identity.Credentials;
using Identity.Principals;
using Identity.Stores;

namespace Identity.Services
{
    /// <summary>
    /// 身份验证服务（AuthenticationService）：课件 2.6 所说的「隐藏在细节里的魔鬼」。
    /// 登录、验证身份、注销这三个过程，总得有个对象装着才算合理 —— 就是它。
    /// </summary>
    /// <remarks>
    /// 它本身不保存任何状态，只是个「协调者」：
    /// 找人问用户（<see cref="IUserStore"/>），找凭证（<see cref="CredentialManager"/>）。
    /// 状态放在那两个对象里，它只负责把顺序串起来。
    /// </remarks>
    public sealed class AuthenticationService
    {
        private readonly IUserStore _userStore;
        private readonly CredentialManager _credentialManager;

        public AuthenticationService(IUserStore userStore, CredentialManager credentialManager)
        {
            _userStore = userStore ?? throw new ArgumentNullException(nameof(userStore));
            _credentialManager = credentialManager ?? throw new ArgumentNullException(nameof(credentialManager));
        }

        /// <summary>
        /// 登录：输入账号密码，输出凭据。
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">账号不存在或密码错误。</exception>
        public string SignIn(string userName, string password)
        {
            // 整条认证链路里，只有这一处会碰密码，也只碰这一次：
            // 校验通过后立刻换成凭据，密码不再往下传。
            IUserPrincipal? principal = _userStore.ValidateUser(userName, password);

            if (principal is null)
                throw new UnauthorizedAccessException("用户名或密码错误。");

            return _credentialManager.CreateCredential(principal);
        }

        /// <summary>
        /// 验证身份：输入凭据，输出身份验证结果。
        /// 注意这里**不抛异常** —— 验不过是一个正常业务结果（比如凭据过期），不是程序错误。
        /// </summary>
        public AuthenticateResult Authenticate(string credential)
        {
            IUserPrincipal? principal = _credentialManager.GetCredential(credential);
            return new AuthenticateResult(principal, credential);
        }

        /// <summary>
        /// 注销：让这把凭据失效。不区分是否存在，注销一个不存在的凭据不算错误。
        /// </summary>
        public void SignOut(string credential) => _credentialManager.RemoveCredential(credential);
    }
}
