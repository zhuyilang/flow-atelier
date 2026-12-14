namespace Identity.Credentials
{
    /// <summary>
    /// 有效期：证书的生效区间 [NotBefore, NotAfter]。
    /// 对应课件 2.2「有效期（Validity）」，复合结构，无需再细化。
    /// </summary>
    /// <remarks>
    /// 判定方式是「惰性过期」：不在后台死盯时钟，而是**每次取用凭据时**才判一次。
    /// 课件 2.6 对「过期时钟每分钟遍历字典」的评价是「上古的低效做法」——
    /// 本基座以惰性判定为主，周期清扫只作兜底（见 CredentialManager）。
    /// </remarks>
    public sealed class Validity
    {
        public Validity(DateTime notBefore, DateTime notAfter)
        {
            if (notAfter < notBefore)
                throw new ArgumentException("结束时间不能早于开始时间。", nameof(notAfter));

            NotBefore = notBefore;
            NotAfter = notAfter;
        }

        /// <summary>生效时间（UTC）。</summary>
        public DateTime NotBefore { get; }

        /// <summary>失效时间（UTC）。</summary>
        public DateTime NotAfter { get; }

        /// <summary>判定某个时刻是否落在有效期内。</summary>
        public bool IsValid(DateTime time) => time >= NotBefore && time <= NotAfter;
    }
}
