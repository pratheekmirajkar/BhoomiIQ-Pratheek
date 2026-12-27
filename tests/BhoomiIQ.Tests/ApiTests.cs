using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BhoomiIQ;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
namespace BhoomiIQ.Tests;
public class TestMail : IEmailSender
{
    public Dictionary<string,string> Links {get;}=new();
    public Task Send(string to,string subject,string message,string link,CancellationToken ct){Links[to]=link;return Task.CompletedTask;}
}
public class TestApp:WebApplicationFactory<Program>
{
    public TestMail Mail{get;}=new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default","Host=localhost;Database=unused");
        builder.UseSetting("Jwt:Key","test-only-key-which-is-32-bytes-long-000");
        builder.UseSetting("Frontend:Origin","https://test.local");
        builder.UseSetting("Admin:Email","owner@example.test");
        var dbName="BhoomiIQ-tests-"+Guid.NewGuid();
        builder.ConfigureServices(s=>{
            s.RemoveAll<DbContextOptions<AppDb>>();
            s.RemoveAll<IDbContextOptionsConfiguration<AppDb>>();
            s.AddDbContext<AppDb>(o=>o.UseInMemoryDatabase(dbName, InMemoryRoot));
            s.RemoveAll<IEmailSender>();s.AddSingleton<IEmailSender>(Mail);
        });
    }
    private static readonly Microsoft.EntityFrameworkCore.Storage.InMemoryDatabaseRoot InMemoryRoot=new();
}
public class ApiTests
{
    static async Task<string> Register(HttpClient client,TestMail mail,string email)
    {
        const string pw="Test-Password!123";
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/auth/register",new{email,password=pw})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.PostAsJsonAsync("/api/auth/login",new{email,password=pw})).StatusCode);
        var query=QueryHelpers.ParseQuery(new Uri(mail.Links[email]).Query);
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/auth/verify",new{email,token=query["token"].ToString()})).StatusCode);
        var login=await client.PostAsJsonAsync("/api/auth/login",new{email,password=pw});
        login.EnsureSuccessStatusCode();var doc=await login.Content.ReadFromJsonAsync<JsonElement>();return doc.GetProperty("token").GetString()!;
    }
    [Fact]public async Task AuthAndPrivateReports()
    {
        await using var factory=new TestApp();using var client=factory.CreateClient();
        var input=new ReportInput("Test",12.33014,76.55204,5,"ResidentialPlot",null,null,null,null);
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/demo/research",input)).StatusCode);
        var refreshed=await client.PostAsJsonAsync("/api/demo/research/refresh",input);
        refreshed.EnsureSuccessStatusCode();
        var snapshot=await refreshed.Content.ReadFromJsonAsync<ReportResult>();
        Assert.Equal("NotConfigured",snapshot!.MarketData?.Status);
        Assert.Equal(0,snapshot.Estimate.Count);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/reports/")).StatusCode);
        var token=await Register(client,factory.Mail,"alpha@example.test");
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/api/admin/evidence/")).StatusCode);
        var saved=await client.PostAsJsonAsync("/api/reports/",input);Assert.Equal(HttpStatusCode.Created,saved.StatusCode);
        var json=await saved.Content.ReadFromJsonAsync<JsonElement>();var id=json.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/reports/"+id)).StatusCode);
        client.DefaultRequestHeaders.Authorization=null;
        var other=await Register(client,factory.Mail,"beta@example.test");client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",other);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("/api/reports/"+id)).StatusCode);
    }
    [Fact]public async Task PasswordResetInvalidatesOldToken()
    {
        await using var factory=new TestApp();using var client=factory.CreateClient();
        var email="reset@example.test";var token=await Register(client,factory.Mail,email);
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/auth/forgot",new{email})).StatusCode);
        var reset=QueryHelpers.ParseQuery(new Uri(factory.Mail.Links[email]).Query)["token"].ToString();
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/auth/reset",new{email,token=reset,password="New-TestPassword!456"})).StatusCode);
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/reports/")).StatusCode);
    }

    [Fact]public async Task AdminUserManagementIsProtectedAndBlockRevokesSession()
    {
        await using var factory=new TestApp();using var client=factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/admin/users/")).StatusCode);
        var memberToken=await Register(client,factory.Mail,"member@example.test");
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",memberToken);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/api/admin/users/")).StatusCode);
        string memberId;
        await using(var scope=factory.Services.CreateAsyncScope())
        {
            var users=scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            Assert.True((await roles.CreateAsync(new IdentityRole("Admin"))).Succeeded);
            var owner=new AppUser{Email="owner@example.test",UserName="owner@example.test",EmailConfirmed=true,RegisteredAt=DateTimeOffset.UtcNow};
            Assert.True((await users.CreateAsync(owner,"Test-Password!123")).Succeeded);
            Assert.True((await users.AddToRoleAsync(owner,"Admin")).Succeeded);
            memberId=(await users.FindByEmailAsync("member@example.test"))!.Id;
        }
        client.DefaultRequestHeaders.Authorization=null;
        var login=await client.PostAsJsonAsync("/api/auth/login",new{email="owner@example.test",password="Test-Password!123"});
        login.EnsureSuccessStatusCode();
        var ownerToken=(await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",ownerToken);
        var list=await client.GetAsync("/api/admin/users/?search=member");
        list.EnsureSuccessStatusCode();
        var raw=await list.Content.ReadAsStringAsync();
        Assert.Contains("member@example.test",raw);Assert.DoesNotContain("passwordHash",raw);Assert.DoesNotContain("securityStamp",raw);
        Assert.Equal(HttpStatusCode.NoContent,(await client.PutAsJsonAsync("/api/admin/users/"+memberId+"/block",new{blocked=true})).StatusCode);
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",memberToken);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/reports/")).StatusCode);
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",ownerToken);
        Assert.Equal(HttpStatusCode.NoContent,(await client.PutAsJsonAsync("/api/admin/users/"+memberId+"/block",new{blocked=false})).StatusCode);
        var logs=await client.GetStringAsync("/api/admin/users/audit");
        Assert.Contains("Block",logs);Assert.Contains("Unblock",logs);
        Assert.Equal(HttpStatusCode.NoContent,(await client.PutAsJsonAsync("/api/admin/users/"+memberId+"/role",new{admin=true})).StatusCode);
        Assert.Contains("GrantAdmin",await client.GetStringAsync("/api/admin/users/audit"));
    }
    [Fact]public void MigrationSnapshotMatchesCurrentModel()
    {
        using var db=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost;Database=unused").Options);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
