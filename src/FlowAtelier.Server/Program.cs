using FlowAtelier.Server.Data;
using FlowAtelier.Server.Infrastructure;
using FlowAtelier.Server.Services;
using Identity.Authorization;
using Identity.Stores;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .WriteTo.Console());

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(new
        {
            code = "INVALID_ARGUMENT",
            message = "提交的数据格式有误，请检查必填项。",
            traceId = context.HttpContext.TraceIdentifier
        });
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// ── 数据库配置：默认 MySQL（Pomelo EF Core），支持通过 Database:Provider=InMemory 供自动化测试切换（可移植性） ──
builder.Services.AddDbContextFactory<FlowAtelierDbContext>((sp, options) =>
{
    IConfiguration cfg = sp.GetRequiredService<IConfiguration>();
    string provider = cfg["Database:Provider"] ?? "MySql";
    string inMemoryDbName = cfg["Database:InMemoryName"] ?? "FlowAtelierTestDb";

    if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
    {
        options.UseInMemoryDatabase(inMemoryDbName);
    }
    else
    {
        string connStr = cfg.GetConnectionString("Default")
            ?? throw new InvalidOperationException("缺少数据库连接配置 ConnectionStrings:Default。");
        string verText = cfg["Database:MySqlServerVersion"] ?? "8.0.36";
        options.UseMySql(connStr, new MySqlServerVersion(Version.Parse(verText)));
    }
});

builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<FlowAtelierDbContext>>().CreateDbContext());

// ── 原样接入实验六 Identity 认证授权底座 ──
builder.Services.AddSingleton<IUserStore, DbUserStore>();
builder.Services.AddIdentityServices();
builder.Services.AddSingleton<IUserRoleSource, DbUserRoleSource>();
builder.Services.AddSingleton<IRolePermissionSource, DbRolePermissionSource>();

// ── 业务服务层 ──
builder.Services.AddSingleton<DataSeeder>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<RbacAdminService>();
builder.Services.AddScoped<DiagramService>();
builder.Services.AddScoped<ShareService>();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseCors();

// 挂载本地自托管 draw.io 静态资源（若存在 third-party/drawio/src/main/webapp）
string drawioWebapp = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "third-party", "drawio", "src", "main", "webapp"));
if (Directory.Exists(drawioWebapp))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(drawioWebapp),
        RequestPath = "/drawio"
    });
}

app.UseRouting();

// T6 管道顺序：先认证（Token -> IUserPrincipal），后判权（[RequirePermission] -> AuthorizationService）
app.UseCredentialAuthentication();
app.UseCredentialAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Services.GetRequiredService<DataSeeder>().Seed();
app.Run();

public partial class Program
{
}
