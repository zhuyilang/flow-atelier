using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FlowAtelier.Server.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FlowAtelier.Tests;

public sealed class FlowAtelierWebFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "FlowAtelierTest_" + Guid.NewGuid().ToString("N");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "InMemory",
                ["Database:InMemoryName"] = _dbName
            });
        });
    }
}

public sealed class FlowAtelierIntegrationTests
{
    private static async Task<string> LoginAsync(HttpClient client, string userName, string password)
    {
        HttpResponseMessage res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password));
        res.EnsureSuccessStatusCode();
        LoginResponse? body = await res.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        return body!.Token;
    }

    private static HttpClient WithToken(FlowAtelierWebFactory factory, string token)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Auth_Logout_ImmediatelyInvalidatesToken_And_BlocksAnonymous()
    {
        using FlowAtelierWebFactory factory = new();
        HttpClient anon = factory.CreateClient();

        // R1: 匿名访问业务接口返回 401
        HttpResponseMessage anonRes = await anon.GetAsync("/api/diagrams/my");
        Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

        // T5: 登录后可访问，登出后原凭据立即失效
        string token = await LoginAsync(anon, "alice", "User@123");
        HttpClient alice = WithToken(factory, token);
        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync("/api/diagrams/my")).StatusCode);

        HttpResponseMessage logoutRes = await alice.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        HttpResponseMessage afterLogout = await alice.GetAsync("/api/diagrams/my");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task Rbac_AdminCanViewMetadata_CannotReadOtherUsersDiagramContent()
    {
        using FlowAtelierWebFactory factory = new();
        HttpClient anon = factory.CreateClient();

        string aliceToken = await LoginAsync(anon, "alice", "User@123");
        string adminToken = await LoginAsync(anon, "admin", "Admin@123");
        HttpClient alice = WithToken(factory, aliceToken);
        HttpClient admin = WithToken(factory, adminToken);

        // 普通用户无权访问管理员接口 -> 403
        Assert.Equal(HttpStatusCode.Forbidden, (await alice.GetAsync("/api/admin/users")).StatusCode);

        // Alice 新建一张私有图
        HttpResponseMessage createRes = await alice.PostAsJsonAsync("/api/diagrams",
            new CreateDiagramRequest("Alice 机密架构图", null, "<mxfile>secret-xml</mxfile>"));
        createRes.EnsureSuccessStatusCode();
        DiagramDetailDto? diagram = await createRes.Content.ReadFromJsonAsync<DiagramDetailDto>();
        Assert.NotNull(diagram);

        // Admin 可以查全站元数据，但 JSON 不含 XmlContent
        HttpResponseMessage metaRes = await admin.GetAsync("/api/admin/diagrams/metadata");
        metaRes.EnsureSuccessStatusCode();
        string metaJson = await metaRes.Content.ReadAsStringAsync();
        Assert.Contains("Alice 机密架构图", metaJson);
        Assert.DoesNotContain("secret-xml", metaJson);

        // Admin 尝试读取 Alice 的图内容 -> 403 越权拒绝
        HttpResponseMessage forbidRes = await admin.GetAsync($"/api/diagrams/{diagram!.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidRes.StatusCode);
    }

    [Fact]
    public async Task Concurrency_VersionRollback_And_Retention20()
    {
        using FlowAtelierWebFactory factory = new();
        HttpClient anon = factory.CreateClient();
        HttpClient alice = WithToken(factory, await LoginAsync(anon, "alice", "User@123"));
        HttpClient bob = WithToken(factory, await LoginAsync(anon, "bob", "User@123"));

        // 创建 v1
        DiagramDetailDto diagram = (await (await alice.PostAsJsonAsync("/api/diagrams",
            new CreateDiagramRequest("并发测试图", null, "<mxfile>v1</mxfile>"))).Content.ReadFromJsonAsync<DiagramDetailDto>())!;

        // 授予 Bob 编辑权
        HttpResponseMessage addCollab = await alice.PostAsJsonAsync($"/api/diagrams/{diagram.Id}/collaborators",
            new AddCollaboratorRequest("bob", "Edit"));
        addCollab.EnsureSuccessStatusCode();

        // Alice 基于 v1 保存 -> v2
        HttpResponseMessage saveAlice = await alice.PutAsJsonAsync($"/api/diagrams/{diagram.Id}/save",
            new SaveDiagramRequest("<mxfile>v2-alice</mxfile>", BaseVersion: 1));
        saveAlice.EnsureSuccessStatusCode();

        // Bob 仍基于 v1 保存且未强制覆盖 -> R6 返回 409 Conflict
        HttpResponseMessage conflictBob = await bob.PutAsJsonAsync($"/api/diagrams/{diagram.Id}/save",
            new SaveDiagramRequest("<mxfile>v2-bob</mxfile>", BaseVersion: 1, ForceOverwrite: false));
        Assert.Equal(HttpStatusCode.Conflict, conflictBob.StatusCode);
        string conflictText = await conflictBob.Content.ReadAsStringAsync();
        Assert.Contains("VERSION_CONFLICT", conflictText);

        // Bob 选择覆盖保存 -> v3
        HttpResponseMessage forceBob = await bob.PutAsJsonAsync($"/api/diagrams/{diagram.Id}/save",
            new SaveDiagramRequest("<mxfile>v3-bob-overwrite</mxfile>", BaseVersion: 1, ForceOverwrite: true));
        forceBob.EnsureSuccessStatusCode();
        DiagramDetailDto v3 = (await forceBob.Content.ReadFromJsonAsync<DiagramDetailDto>())!;
        Assert.Equal(3, v3.CurrentVersion);

        // R7 回滚到 v1 -> 生成 v4，且历史记录保留
        HttpResponseMessage rollbackRes = await alice.PostAsync($"/api/diagrams/{diagram.Id}/versions/1/rollback", null);
        rollbackRes.EnsureSuccessStatusCode();
        DiagramDetailDto v4 = (await rollbackRes.Content.ReadFromJsonAsync<DiagramDetailDto>())!;
        Assert.Equal(4, v4.CurrentVersion);
        Assert.Equal("<mxfile>v1</mxfile>", v4.XmlContent);

        List<DiagramVersionItemDto> versions = (await alice.GetFromJsonAsync<List<DiagramVersionItemDto>>($"/api/diagrams/{diagram.Id}/versions"))!;
        Assert.Equal(4, versions.Count);
    }

    [Fact]
    public async Task ShareLink_TokenValidation_And_OwnershipTransfer_And_FolderDelete()
    {
        using FlowAtelierWebFactory factory = new();
        HttpClient anon = factory.CreateClient();
        HttpClient alice = WithToken(factory, await LoginAsync(anon, "alice", "User@123"));
        HttpClient bob = WithToken(factory, await LoginAsync(anon, "bob", "User@123"));

        // C1 + R9: 建文件夹、建图、删文件夹后图移至根目录
        FolderDto folder = (await (await alice.PostAsJsonAsync("/api/folders", new FolderUpsertRequest("架构组"))).Content.ReadFromJsonAsync<FolderDto>())!;
        DiagramDetailDto diagram = (await (await alice.PostAsJsonAsync("/api/diagrams",
            new CreateDiagramRequest("共享与转交图", folder.Id, "<mxfile>share-xml</mxfile>"))).Content.ReadFromJsonAsync<DiagramDetailDto>())!;

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/folders/{folder.Id}")).StatusCode);
        DiagramDetailDto afterFolderDel = (await alice.GetFromJsonAsync<DiagramDetailDto>($"/api/diagrams/{diagram.Id}"))!;
        Assert.Null(afterFolderDel.FolderId);

        // E1 + E2 + T7: 生成分享链接 -> 匿名访问成功 -> 撤销后立即失效
        ShareLinkDto link = (await (await alice.PostAsJsonAsync($"/api/diagrams/{diagram.Id}/share/link",
            new CreateShareLinkRequest(7))).Content.ReadFromJsonAsync<ShareLinkDto>())!;

        HttpResponseMessage guestOk = await anon.GetAsync($"/api/public/share/{link.Token}");
        guestOk.EnsureSuccessStatusCode();
        GuestDiagramDto guestBody = (await guestOk.Content.ReadFromJsonAsync<GuestDiagramDto>())!;
        Assert.Equal("<mxfile>share-xml</mxfile>", guestBody.XmlContent);

        // 无效 token -> 404
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/api/public/share/invalid-token-xyz")).StatusCode);

        // 撤销后立即 403
        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/diagrams/{diagram.Id}/share/link")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await anon.GetAsync($"/api/public/share/{link.Token}")).StatusCode);

        // E4 + R5: Alice 转交所有权给 Bob -> 原所有者降为 Edit，失去删除权
        Assert.Equal(HttpStatusCode.NoContent, (await alice.PostAsJsonAsync($"/api/diagrams/{diagram.Id}/transfer",
            new TransferOwnershipRequest("bob"))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await alice.DeleteAsync($"/api/diagrams/{diagram.Id}")).StatusCode);
        DiagramDetailDto bobView = (await bob.GetFromJsonAsync<DiagramDetailDto>($"/api/diagrams/{diagram.Id}"))!;
        Assert.Equal("Owner", bobView.AccessRole);
    }
}
