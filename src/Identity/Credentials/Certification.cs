using Identity.Principals;

namespace Identity.Credentials
{
    /// <summary>
    /// 证书（Certification）：身份验证成功后，由身份验证服务颁发的身份凭证。
    /// 对应课件 2.2「证书的基本结构」：颁发者 / 颁发对象 / 有效期 / 声明 / 签名。
    /// </summary>
    /// <remarks>
    /// 本基座采用「凭据体系」：证书留在服务端（<see cref="CredentialManager"/> 的字典里），
    /// 只把一把钥匙 —— 凭据（16 位随机串）—— 发给客户端。
    /// <para>
    /// 声明（Claims）是本课的**授权载体**：把角色写进这里，
    /// 授权就是「看声明里的角色够不够」，不新建 Role / Permission 表（见第 5 课教学口径）。
    /// </para>
    /// <para>
    /// Subject 与 Validity 用 <c>required</c> 修饰：缺了这两样证书根本不成立，
    /// 让编译器把「忘了赋值」挡在编译期 —— 这正是课件 4.1 里 AI 犯过的那个错（设了 init 却没在构造时赋值）。
    /// </para>
    /// </remarks>
    public sealed class Certification
    {
        /// <summary>颁发者名称，也是签名的组成部分。</summary>
        public const string DefaultIssuer = "Identity";

        /// <summary>颁发者：记录证书由谁颁发。</summary>
        public string Issuer { get; init; } = DefaultIssuer;

        /// <summary>颁发对象：证书发给哪个实体。</summary>
        public required IUserPrincipal Subject { get; init; }

        /// <summary>有效期：证书的生效区间。</summary>
        public required Validity Validity { get; init; }

        /// <summary>
        /// 签名：由 <see cref="CredentialManager"/> 用 HMAC-SHA256 算出，用于发现证书被外部改写。
        /// 凭据体系下证书本来不出服务端，这道校验防的是「缓存被篡改 / 反序列化回来被人动过」。
        /// </summary>
        public string Signature { get; init; } = string.Empty;

        /// <summary>证书声明：键值对，本课用它承载角色。</summary>
        public Dictionary<string, string> Claims { get; init; } = [];
    }
}
