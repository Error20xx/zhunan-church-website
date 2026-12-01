using System.Security.Claims;
using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class ApiWebApplicationFactoryTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient _client;
    public ApiWebApplicationFactoryTests(ApiWebApplicationFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Health_Returns200() => Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/health")).StatusCode);

    [Fact]
    public async Task PublicList_Returns200() => Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/testimonies?page=1&pageSize=6")).StatusCode);

    [Fact]
    public async Task PublicDetailMissing_Returns404() => Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/testimonies/999")).StatusCode);

    [Fact]
    public async Task InvalidQuery_Returns400() => Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/api/testimonies?pageSize=0")).StatusCode);

    [Fact]
    public async Task AdminWithoutCredentials_Returns401() => Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/admin/testimonies")).StatusCode);

    [Theory]
    [InlineData("invalid")]
    [InlineData("expired")]
    public async Task InvalidOrExpiredTestCredential_Returns401(string value)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/testimonies");
        request.Headers.Add("X-Test-Auth", value);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task RegularAuthenticatedUser_Returns403ForAdminApiAndAdminMe()
    {
        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/admin/testimonies");
        list.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(list)).StatusCode);
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/admin/me");
        me.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(me)).StatusCode);
    }

    [Fact]
    public async Task AdminIdentity_CanAccessAdminMeAndAdminList()
    {
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/admin/me");
        me.Headers.Add("X-Test-Auth", "admin");
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(me)).StatusCode);
        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/admin/testimonies");
        list.Headers.Add("X-Test-Auth", "admin");
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(list)).StatusCode);
    }

    [Fact]
    public async Task RegularUserCannotUploadOrDeleteImages()
    {
        using var upload = new HttpRequestMessage(HttpMethod.Post, "/api/admin/testimonies/1/image")
        {
            Content = new MultipartFormDataContent()
        };
        upload.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(upload)).StatusCode);
        using var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/testimonies/1/image");
        delete.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(delete)).StatusCode);
    }

    [Fact]
    public async Task RegularUserCannotUpdateOrDeleteAnyArticleId()
    {
        using var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/testimonies/999") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        put.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(put)).StatusCode);
        using var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/testimonies/999");
        delete.Headers.Add("X-Test-Auth", "user");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(delete)).StatusCode);
    }

    [Fact]
    public async Task AdminMissingArticleId_Returns404WithoutCrossResourceAccess()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/testimonies/999999");
        request.Headers.Add("X-Test-Auth", "admin");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task AnonymousImageDelete_Returns401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.DeleteAsync("/api/admin/testimonies/999999/image")).StatusCode);
    }

    [Fact]
    public async Task AdminCreateMissingRequiredFields_Returns400WithoutCallingService()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/testimonies")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Test-Auth", "admin");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminCreateInvalidJson_Returns400()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/testimonies")
        {
            Content = new StringContent("{not-json", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Test-Auth", "admin");
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task AdminCreateUnsupportedContentType_Returns415()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/testimonies")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "text/plain")
        };
        request.Headers.Add("X-Test-Auth", "admin");
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task UnexpectedServiceException_ReturnsSafe500Response()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/testimonies")
        {
            Content = new StringContent("{\"title\":\"測試\",\"excerpt\":\"摘要\",\"author\":\"作者\",\"category\":\"得救\",\"date\":\"2026-01-01\",\"content\":[\"內容\"]}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Test-Auth", "admin");
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("NotImplementedException", body);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DatabaseHealth_IsDevelopmentOnlyAndUnavailableWithoutConnection() => Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _client.GetAsync("/api/health/database")).StatusCode);

    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://127.0.0.1:5173")]
    public async Task DevelopmentCors_AllowsConfiguredOrigins(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "Authorization,Content-Type");
        var response = await _client.SendAsync(request);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("GET", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task DevelopmentCors_DoesNotAllowUnknownOrigin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        request.Headers.TryAddWithoutValidation("Origin", "https://unknown.example");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
        var response = await _client.SendAsync(request);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

}

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Supabase:AdminUserIds:0"] = "11111111-1111-1111-1111-111111111111",
            ["ConnectionStrings:Supabase"] = ""
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITestimonyService>();
            services.AddSingleton<ITestimonyService, PipelineFakeService>();
            services.RemoveAll<IConfigureOptions<AuthenticationOptions>>();
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(JwtBearerDefaults.AuthenticationScheme, _ => { });
        });
    }
}

internal sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options, Microsoft.Extensions.Logging.ILoggerFactory logger, System.Text.Encodings.Web.UrlEncoder encoder) : base(options, logger, encoder) { }
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("X-Test-Auth")) return Task.FromResult(AuthenticateResult.NoResult());
        var credential = Request.Headers["X-Test-Auth"].ToString();
        if (credential is "invalid" or "expired") return Task.FromResult(AuthenticateResult.Fail("Invalid test credential."));
        var id = credential == "admin" ? "11111111-1111-1111-1111-111111111111" : "22222222-2222-2222-2222-222222222222";
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", id)], "Test"));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
    }
}

internal sealed class PipelineFakeService : ITestimonyService
{
    public Task<PagedResult<TestimonyDto>> GetPublishedAsync(TestimonyQueryParameters q, CancellationToken c) => Task.FromResult(new PagedResult<TestimonyDto>());
    public Task<TestimonyDto?> GetPublishedByIdAsync(long id, CancellationToken c) => Task.FromResult<TestimonyDto?>(null);
    public Task<PagedResult<TestimonyDto>> GetAdminAsync(TestimonyQueryParameters q, CancellationToken c) => Task.FromResult(new PagedResult<TestimonyDto>());
    public Task<TestimonyStatisticsDto> GetStatisticsAsync(CancellationToken c) => Task.FromResult(new TestimonyStatisticsDto());
    public Task<TestimonyDto?> GetAdminByIdAsync(long id, CancellationToken c) => Task.FromResult<TestimonyDto?>(null);
    public Task<TestimonyDto> CreateAsync(CreateTestimonyRequest r, CancellationToken c) => throw new NotImplementedException();
    public Task<TestimonyDto?> UpdateAsync(long id, UpdateTestimonyRequest r, CancellationToken c) => throw new NotImplementedException();
    public Task<string?> GetImagePathAsync(long id, CancellationToken c) => Task.FromResult<string?>(null);
    public Task<TestimonyDto?> SetImagePathAsync(long id, string? path, CancellationToken c) => Task.FromResult<TestimonyDto?>(null);
    public Task<bool> DeleteAsync(long id, CancellationToken c) => Task.FromResult(false);
    public Task<BulkDeleteTestimoniesResponse?> BulkDeleteAsync(BulkDeleteTestimoniesRequest r, CancellationToken c) => Task.FromResult<BulkDeleteTestimoniesResponse?>(null);
}
