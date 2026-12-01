using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json;

namespace ZhunanChurch.Api.Auth;

public interface ISupabaseJwksRetriever : IConfigurationRetriever<OpenIdConnectConfiguration>;

public sealed class SupabaseJwksRetriever(HttpClient client) : ISupabaseJwksRetriever
{
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("JWKS endpoint must use HTTPS.");
        using var response = await client.GetAsync(uri, cancel);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancel);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancel);
        var keySet = new JsonWebKeySet(document.RootElement.GetRawText());
        var configuration = new OpenIdConnectConfiguration();
        foreach (var key in keySet.GetSigningKeys()) configuration.SigningKeys.Add(key);
        return configuration;
    }
}
