using Identity.Authorization;
using Identity.Credentials;
using Identity.Services;
using Identity.Stores;

// 把扩展方法放进这个命名空间，使用方只要有 IServiceCollection 就已经 using 过了，
// 不需要额外引用任何命名空间。这与实验 3 的做法一致。
namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>身份认证及授权类库的注册入口。</summary>
    public static class IdentityServiceCollectionExtensions
    {
        /// <summary>
        /// 注册身份认证与授权所需的服务。
        /// </summary>
        /// <remarks>
        /// 生命周期不是随手写的：
        /// <list type="bullet">
        /// <item><see cref="CredentialManager"/> 用 <b>单例</b>：凭据字典必须全进程共享，
        /// 否则 A 请求签发的凭据，B 请求根本不认识。</item>
        /// <item><see cref="AuthenticationService"/> / <see cref="AuthorizationService"/> 用 <b>瞬时</b>：
        /// 它们没有状态，每次解析一个都无所谓。</item>
        /// <item>UA / PA 的默认实现用 <b>单例</b>：上课演示要的就是「一份数据、随时可读」。</item>
        /// </list>
        /// 用户仓库（<see cref="IUserStore"/>）不在这里注册 —— 它属于另一个模块，
        /// 由使用方自己调 <c>AddUserStore()</c>。这就是依赖转置要的效果：本类库不认识任何具体存储。
        /// <para>
        /// ⚠️ 这里注册的 <see cref="InMemoryUserRoleSource"/> / <see cref="InMemoryRolePermissionSource"/>
        /// 是**课堂演示用**的实现（权限写死成三个，角色只有 admin / guest）。
        /// 真实项目请再注册一次自己的实现把它们覆盖掉 —— 后注册的胜出。
        /// </para>
        /// </remarks>
        public static IServiceCollection AddIdentityServices(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<CredentialManager>();

            services.AddTransient<AuthenticationService>();

            // 演示用的 UA / PA：先给一份能跑的，学生要换随时覆盖。
            services.AddSingleton<IUserRoleSource, InMemoryUserRoleSource>();
            services.AddSingleton<IRolePermissionSource, InMemoryRolePermissionSource>();

            services.AddTransient<AuthorizationService>();

            return services;
        }

        /// <summary>
        /// 把演示数据准备到位：三个账号（student / teacher / admin）、它们的角色、角色对应的权限。
        /// </summary>
        /// <remarks>
        /// 课堂演示只要这一句，就省掉了「建文件、敲两条用户、再分配角色」的全过程：
        /// <code>
        /// IServiceProvider provider = services.BuildServiceProvider();
        /// provider.EnsureCreate();
        ///
        /// string credential = provider.GetRequiredService&lt;AuthenticationService&gt;().SignIn("admin", "Passw0rd!");
        /// </code>
        /// <para>
        /// 三条设计约定：
        /// <list type="number">
        /// <item><b>可重复调用</b>：已存在的账号不重建、不覆盖密码，调一百次结果一样。</item>
        /// <item><b>只补不删</b>：不动你已经加进去的数据，方便课上边讲边加。</item>
        /// <item><b>缺谁补谁</b>：没注册 <see cref="IUserStoreSeeder"/>（比如换成数据库实现）时安静跳过，
        /// 不抛异常 —— 那种情况下演示数据该由迁移脚本负责。</item>
        /// </list>
        /// </para>
        /// </remarks>
        /// <param name="provider">已构建的服务提供者。</param>
        /// <returns>同一个 <paramref name="provider"/>，便于链式书写。</returns>
        public static IServiceProvider EnsureCreate(this IServiceProvider provider)
        {
            ArgumentNullException.ThrowIfNull(provider);

            // ① 演示账号：属于存储模块的事，本类库只认 IUserStoreSeeder 这个接口。
            provider.GetService<IUserStoreSeeder>()?.EnsureDemoUsers();

            // ② 演示账号的角色：只有内置的内存版才需要播种；
            //    换成持久化实现时，角色本来就存在自己的存储里，这里自然跳过。
            if (provider.GetService<IUserRoleSource>() is InMemoryUserRoleSource demoUserRoles)
                demoUserRoles.EnsureDemoAssignments();

            // ③ 演示角色的权限（PA）：同理，只有内存版才需要。
            //    权限也是**演示数据**，所以和账号、角色一样，统一从这一个入口进来 ——
            //    学生只要记住一句 EnsureCreate()，不必再去翻哪个类里写死了什么。
            if (provider.GetService<IRolePermissionSource>() is InMemoryRolePermissionSource demoPermissions)
                demoPermissions.EnsureDemoPermissions();

            return provider;
        }

    }
}
