using System.Security.Cryptography;
using System.Text;
using Identity.Principals;

namespace Identity.Credentials
{
    /// <summary>
    /// 凭据管理器（CredentialManager）：生成、保存、查找、作废凭据。
    /// 对应课件 2.6「凭据管理器」—— 本体就是一个字典，键是凭据，值是证书。
    /// </summary>
    /// <remarks>
    /// 三件必须知道的事：
    /// <list type="number">
    /// <item>凭据本该是随机串（真实系统用密码学随机数，不能用 Random.Shared —— 后者可预测）。
///      本项目使用密码学随机凭据，不能从用户名推导。</item>
    /// <item>过期以「惰性判定」为主：取凭据时才看有效期，过期就地删除。周期清扫只是兜底，不是主逻辑。</item>
    /// <item>字典是共享的可变状态，Web 里同时有几十个请求在读写它，所以每次访问都要加锁。</item>
    /// </list>
    /// </remarks>
    public sealed class CredentialManager : IDisposable
    {
        /// <summary>凭据默认有效期：24 小时（与实验 3 一致）。</summary>
        public static readonly TimeSpan DefaultLifetime = TimeSpan.FromHours(24);

        /// <summary>兜底清扫的间隔。</summary>
        private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

        private readonly Dictionary<string, Certification> _credentials = new(StringComparer.Ordinal);
        private readonly object _gate = new();
        private readonly TimeProvider _timeProvider;
        private readonly TimeSpan _lifetime;
        private readonly byte[] _signingKey = RandomNumberGenerator.GetBytes(32);
        private readonly PeriodicTimer _sweepTimer;
        private readonly CancellationTokenSource _shutdown = new();
        private bool _disposed;

        /// <summary>有效期 24 小时、使用系统时钟。</summary>
        public CredentialManager() : this(DefaultLifetime, TimeProvider.System) { }

        /// <summary>指定有效期、使用系统时钟。</summary>
        public CredentialManager(TimeSpan lifetime) : this(lifetime, TimeProvider.System) { }

        /// <summary>
        /// 指定有效期与时间源。
        /// </summary>
        /// <param name="lifetime">凭据有效期。</param>
        /// <param name="timeProvider">时间源。测试时传入假的时钟，就能不睡觉地验证「过期」。</param>
        public CredentialManager(TimeSpan lifetime, TimeProvider timeProvider)
        {
            if (lifetime <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "有效期必须大于零。");

            _lifetime = lifetime;
            _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
            _sweepTimer = new PeriodicTimer(SweepInterval);

            // 兜底清扫：不等它也不关心它，失败也不影响主流程。
            _ = SweepExpiredAsync(_shutdown.Token);
        }

        /// <summary>
        /// 为主体颁发凭据。同一主体在有效期内重复登录，复用同一把凭据（不重复发证）。
        /// </summary>
        /// <param name="principal">已通过身份验证的主体。</param>
        /// <returns>密码学随机生成的凭据。</returns>
        public string CreateCredential(IUserPrincipal principal)
        {
            ArgumentNullException.ThrowIfNull(principal);

            DateTime now = Now();

            lock (_gate)
            {
                string? reusable = null;
                string? expired = null;

                foreach ((string credential, Certification certification) in _credentials)
                {
                    if (certification.Subject.ID != principal.ID)
                        continue;

                    if (certification.Validity.IsValid(now))
                        reusable = credential;
                    else
                        expired = credential;

                    break;
                }

                if (expired is not null)
                    _credentials.Remove(expired);

                if (reusable is not null)
                    return reusable;

                string created = GenerateCredential();
                _credentials[created] = Issue(principal, now);
                return created;
            }
        }

        /// <summary>
        /// 凭据换主体。
        /// </summary>
        /// <param name="credential">客户端出示的凭据。</param>
        /// <returns>凭据有效则返回主体；无此凭据、已过期、或签名被改动过，一律返回 <c>null</c>。</returns>
        public IUserPrincipal? GetCredential(string credential)
            => TryGetCertification(credential, out Certification? certification)
                ? certification!.Subject
                : null;

        /// <summary>
        /// 凭据换证书。授权要读的是**声明**（角色），而 <see cref="GetCredential"/> 只交出主体，
        /// 声明留在证书上 —— 所以要读角色，走这一个。
        /// </summary>
        /// <returns>凭据有效则返回证书；否则 <c>null</c>。</returns>
        public Certification? GetCertification(string credential)
            => TryGetCertification(credential, out Certification? certification)
                ? certification
                : null;

        /// <summary>作废凭据（注销）。</summary>
        public void RemoveCredential(string credential)
        {
            if (string.IsNullOrWhiteSpace(credential))
                return;

            lock (_gate)
            {
                _credentials.Remove(credential);
            }
        }

        /// <summary>
        /// 作废某个主体的全部凭据。禁用或删除用户时调用，避免旧 token 继续生效。
        /// </summary>
        /// <param name="userId">主体编号。</param>
        /// <returns>被作废的凭据数量。</returns>
        public int RemoveCredentialsFor(Guid userId)
        {
            lock (_gate)
            {
                List<string> credentials = _credentials
                    .Where(pair => pair.Value.Subject.ID == userId)
                    .Select(pair => pair.Key)
                    .ToList();

                foreach (string credential in credentials)
                    _credentials.Remove(credential);

                return credentials.Count;
            }
        }

        /// <summary>
        /// 清扫已过期的凭据。由周期时钟调用；测试里也可以直接调，避免等一分钟。
        /// </summary>
        public void SweepExpired()
        {
            DateTime now = Now();

            lock (_gate)
            {
                List<string> expired = _credentials
                    .Where(pair => !pair.Value.Validity.IsValid(now))
                    .Select(pair => pair.Key)
                    .ToList();

                foreach (string credential in expired)
                    _credentials.Remove(credential);
            }
        }

        /// <summary>
        /// 校验并取出证书。三关全过才算有效：存在 → 未过期 → 签名对得上。
        /// 只此一处实现，<see cref="GetCredential"/> 与 <see cref="GetCertification"/> 都走它，
        /// 免得日后改了一处、忘了另一处（那种 bug 只在某条路径上出现，最难查）。
        /// </summary>
        private bool TryGetCertification(string credential, out Certification? certification)
        {
            certification = null;

            if (string.IsNullOrWhiteSpace(credential))
                return false;

            lock (_gate)
            {
                if (!_credentials.TryGetValue(credential, out Certification? found))
                    return false;

                if (!found.Validity.IsValid(Now()) || !VerifySignature(found))
                {
                    _credentials.Remove(credential);
                    return false;
                }

                certification = found;
                return true;
            }
        }

        /// <summary>颁发一张证书：算出有效期，再算出签名。</summary>
        private Certification Issue(IUserPrincipal principal, DateTime notBefore)
        {
            DateTime notAfter = notBefore + _lifetime;

            return new Certification
            {
                Subject = principal,
                Validity = new Validity(notBefore, notAfter),
                Signature = Sign(Certification.DefaultIssuer, principal.ID, notBefore, notAfter)

                // Claims 留空：角色属于授权范畴（RBAC0 的 UA 关系），由授权阶段按需读取。
                // 课件 5.2 第 5 步「把授权结果写入声明以便下次使用」是缓存优化，
                // 本基座刻意不做缓存 —— 见 AuthorizationService 的说明。
            };
        }

        /// <summary>对证书的关键字段做 HMAC-SHA256，得到签名。</summary>
        private string Sign(string issuer, Guid subjectId, DateTime notBefore, DateTime notAfter)
        {
            string payload = $"{issuer}|{subjectId:N}|{notBefore.Ticks}|{notAfter.Ticks}";
            byte[] hash = HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(payload));
            return Convert.ToBase64String(hash);
        }

        /// <summary>重算签名并与证书上的签名比对（定时比较，防时序侧信道）。</summary>
        private bool VerifySignature(Certification certification)
        {
            string expected = Sign(
                certification.Issuer,
                certification.Subject.ID,
                certification.Validity.NotBefore,
                certification.Validity.NotAfter);

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(certification.Signature));
        }

        private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;

        /// <summary>
        /// 生成不可由用户信息推导的随机凭据。
        /// </summary>
        /// <remarks>
        /// </remarks>
        private static string GenerateCredential()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private async Task SweepExpiredAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (await _sweepTimer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                    SweepExpired();
            }
            catch (OperationCanceledException)
            {
                // 正常关闭。
            }
            catch (ObjectDisposedException)
            {
                // 计时器已被释放，同样属于正常关闭。
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _shutdown.Cancel();
            _sweepTimer.Dispose();
            _shutdown.Dispose();
        }
    }
}
