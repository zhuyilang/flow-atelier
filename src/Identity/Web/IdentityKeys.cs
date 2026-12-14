namespace Identity.Web
{
    /// <summary>
    /// 与 HTTP 打交道时用到的固定键名。集中一处，免得一处写 "credential"、另一处写 "Credential"。
    /// </summary>
    public static class IdentityKeys
    {
        /// <summary>
        /// 凭据在 QueryString 里的参数名（本课统一写 <c>?token=</c>，与前面十步一致）。
        /// </summary>
        /// <remarks>
        /// ⚠️ 把凭据放 URL 是**课堂演示的简化**：一个浏览器就能走完全流程，不用装工具、不用开 F12。
        /// 代价要讲清楚 —— URL 会进浏览器历史、服务器访问日志、跨站时的 Referer 头。
        /// 真实项目应当用 Cookie 或 <c>Authorization</c> 请求头（课件 5.4「提高项」第 1 问就是它）。
        /// </remarks>
        public const string CredentialQuery = "token";
    }
}
