using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ZhunanChurch.Api.Auth;

namespace ZhunanChurch.Api.Tests;

public sealed class JwtBearerIntegrationTests : IClassFixture<JwtWebApplicationFactory>
{
    private readonly JwtWebApplicationFactory _factory;
    public JwtBearerIntegrationTests(JwtWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task ValidEs256AdminToken_PassesAdminPolicy()
    {
        var response = await SendAdminAsync(_factory.AdminSubject, _factory.SigningKey);
        Assert.True(response.StatusCode == HttpStatusCode.OK, _factory.AuthenticationError);
    }

    [Fact]
    public async Task InvalidSignature_Returns401()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var response = await SendAdminAsync(_factory.AdminSubject, new ECDsaSecurityKey(other) { KeyId = "key-a" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(-300)]
    [InlineData(300)]
    public async Task InvalidLifetime_Returns401(int offsetSeconds)
    {
        var token = _factory.CreateToken(_factory.AdminSubject, _factory.SigningKey, DateTime.UtcNow.AddSeconds(offsetSeconds), DateTime.UtcNow.AddSeconds(offsetSeconds + 30));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/me");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.Client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task WrongIssuerAndAudience_Return401()
    {
        var token = _factory.CreateToken(_factory.AdminSubject, _factory.SigningKey, DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddMinutes(5), "https://wrong.example/auth/v1", "wrong");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/me");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.Client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task RegularUserToken_IsAuthenticatedButFailsAdminPolicy()
    {
        var response = await SendAdminAsync(_factory.UserSubject, _factory.SigningKey);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UnknownKid_Returns401()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var response = await SendAdminAsync(_factory.AdminSubject, new ECDsaSecurityKey(other) { KeyId = "unknown" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAdminAsync(string subject, SecurityKey key)
    {
        var token = _factory.CreateToken(subject, key, DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddMinutes(5));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/me");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return await _factory.Client.SendAsync(request);
    }
}

public sealed class JwtWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://jwt-test.example/auth/v1";
    public readonly string AdminSubject = "11111111-1111-1111-1111-111111111111";
    public readonly string UserSubject = "22222222-2222-2222-2222-222222222222";
    public ECDsaSecurityKey SigningKey { get; } = CreateKey("key-a");
    public HttpClient Client => CreateClient();
    public FakeJwksRetriever Retriever { get; } = new();
    public string? AuthenticationError { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Supabase:ProjectUrl", "https://jwt-test.example");
        builder.UseSetting("ConnectionStrings:Supabase", "");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Supabase:ProjectUrl"] = "https://jwt-test.example",
            ["Supabase:AdminUserIds:0"] = AdminSubject,
            ["ConnectionStrings:Supabase"] = ""
        }));
        Retriever.Configuration.SigningKeys.Add(SigningKey);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISupabaseJwksRetriever>();
            services.AddSingleton<ISupabaseJwksRetriever>(Retriever);
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                    $"{Issuer}/.well-known/jwks.json", Retriever, new HttpDocumentRetriever { RequireHttps = true });
                options.Events ??= new JwtBearerEvents();
                options.Events.OnAuthenticationFailed = context => { AuthenticationError = context.Exception.GetType().Name + ":" + context.Exception.Message; return Task.CompletedTask; };
            });
            services.RemoveAll<ZhunanChurch.Api.Services.ITestimonyService>();
            services.AddSingleton<ZhunanChurch.Api.Services.ITestimonyService, PipelineFakeService>();
        });
    }

    public string CreateToken(string subject, SecurityKey key, DateTime notBefore, DateTime expires, string? issuer = null, string? audience = null)
    {
        var credentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha256);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer ?? Issuer, audience ?? "authenticated", [new Claim("sub", subject)], notBefore, expires, credentials));
    }

    private static ECDsaSecurityKey CreateKey(string id)
    {
        var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return new ECDsaSecurityKey(ecdsa) { KeyId = id };
    }
}

public sealed class FakeJwksRetriever : ISupabaseJwksRetriever
{
    public OpenIdConnectConfiguration Configuration { get; } = new();
    public Task<OpenIdConnectConfiguration> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel) => Task.FromResult(Configuration);
}
