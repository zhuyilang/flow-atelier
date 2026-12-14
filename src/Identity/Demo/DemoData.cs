namespace Identity.Demo
{
    /// <summary>
    /// 课堂演示用的三个账号。**仅供演示，真实项目请删掉这个文件。**
    /// </summary>
    /// <remarks>
    /// 为什么要把账号写死在类库里：上课时间有限，不能让学生在环境准备上耗掉二十分钟。
    /// 一句 <c>provider.EnsureCreate()</c> 之后，这三个账号就能登进来、能判权、能演示拒绝。
    /// <para>
    /// 主体编号用固定 Guid，不是随手 <c>Guid.NewGuid()</c>：演示数据要**可复现**——
    /// 上次课堂里 admin 的身份，这次还应该是同一个，否则清一次数据就换一个人。
    /// </para>
    /// <para>
    /// ⚠️ 密码等于用户名，是为了让学生「不用记、不用查表」：
    /// <c>student / student</c>、<c>teacher / teacher</c>、<c>admin / admin</c>。
    /// 真实的项目绝不能这么干 —— 这是本课最大的一处教学让步。
    /// </para>
    /// <para>
    /// 三个账号正好对应三种权限，第十步的访问表就靠它们演示：
    /// <list type="bullet">
    /// <item><b>student</b>：只能读（<c>hello.read</c>）；</item>
    /// <item><b>teacher</b>：读 + 彩色渲染；</item>
    /// <item><b>admin</b>：三个权限全有，包括那个有风险的原文直出。</item>
    /// </list>
    /// </para>
    /// </remarks>
    public static class DemoAccounts
    {
        /// <summary>学生账号：权限最少，用来演示「认得你，但你不能进」。</summary>
        public const string StudentUserName = "student";

        /// <summary>学生密码。⚠️ 演示用，等于用户名。</summary>
        public const string StudentPassword = "student";

        /// <summary>学生的主体编号（固定值）。</summary>
        public static readonly Guid StudentId = new("0d1e0a00-0000-4000-8000-000000000003");

        /// <summary>教师账号：比学生多一个渲染权限。</summary>
        public const string TeacherUserName = "teacher";

        /// <summary>教师密码。⚠️ 演示用，等于用户名。</summary>
        public const string TeacherPassword = "teacher";

        /// <summary>教师的主体编号（固定值）。</summary>
        public static readonly Guid TeacherId = new("0d1e0a00-0000-4000-8000-000000000002");

        /// <summary>管理员账号：拥有全部演示权限。</summary>
        public const string AdminUserName = "admin";

        /// <summary>管理员密码。⚠️ 演示用，等于用户名。</summary>
        public const string AdminPassword = "admin";

        /// <summary>管理员的主体编号（固定值）。</summary>
        public static readonly Guid AdminId = new("0d1e0a00-0000-4000-8000-000000000001");
    }

    /// <summary>
    /// 课堂演示用的三个角色。角色名是这套演示数据的约定基准，改这里要同步改权限表。
    /// </summary>
    /// <remarks>
    /// 角色名和账号名故意取成一样（student / teacher / admin）：
    /// 演示时不必再解释「这个账号属于哪个角色」，少一层翻译，少一处抄错。
    /// 真实系统里两者通常不同名，一个账号也可以有多个角色。
    /// </remarks>
    public static class DemoRoles
    {
        /// <summary>学生：只读。</summary>
        public const string Student = "student";

        /// <summary>教师：读 + 改。</summary>
        public const string Teacher = "teacher";

        /// <summary>管理员：全部权限。</summary>
        public const string Admin = "admin";
    }
}
