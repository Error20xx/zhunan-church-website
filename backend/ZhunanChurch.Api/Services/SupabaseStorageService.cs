using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ZhunanChurch.Api.Services;

public sealed class SupabaseStorageService(HttpClient http, IConfiguration configuration, ILogger<SupabaseStorageService> logger) : ISupabaseStorageService
{
    private string Bucket => configuration["Supabase:StorageBucket"] ?? "testimony-images";
    private string Base => $"{configuration["Supabase:ProjectUrl"]?.TrimEnd('/')}/storage/v1/object/{Bucket}";
    private void Authorize(HttpRequestMessage request)
    {
        var key = configuration["Supabase:ServiceRoleKey"] ?? throw new InvalidOperationException("Storage credentials are not configured.");
        request.Headers.TryAddWithoutValidation("apikey", key);
    }
    public async Task UploadAsync(string path, Stream content, string contentType, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Base}/{path}") { Content = new StreamContent(content) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType); Authorize(request);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Storage upload failed.");
    }
    public async Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        logger.LogInformation("Storage DeleteAsync entered. ImagePath={ImagePath}, Bucket={Bucket}, PathPresent={PathPresent}.", path, Bucket, !string.IsNullOrWhiteSpace(path));
        logger.LogInformation("Supabase Storage delete requested. ImagePath={ImagePath}, Bucket={Bucket}, PathPresent={PathPresent}.", path, Bucket, !string.IsNullOrWhiteSpace(path));
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"{Base}/{path}"); Authorize(request);
        using var response = await http.SendAsync(request, cancellationToken);
        var notFound = response.StatusCode == System.Net.HttpStatusCode.NotFound;
        logger.LogInformation("Supabase Storage delete response. HttpStatusCode={HttpStatusCode}, Succeeded={Succeeded}, NotFoundTreatedAsSuccess={NotFoundTreatedAsSuccess}.", (int)response.StatusCode, response.IsSuccessStatusCode, notFound);
        if (!response.IsSuccessStatusCode && !notFound)
        {
            logger.LogWarning("Supabase Storage delete failed. FailureType=HttpStatus, HttpStatusCode={HttpStatusCode}.", (int)response.StatusCode);
            throw new InvalidOperationException("Storage cleanup failed.");
        }
    }
    public async Task<string?> CreateSignedUrlAsync(string path, long testimonyId, TimeSpan expiresIn, CancellationToken cancellationToken)
    {
        if (!IsManagedPath(path, testimonyId) || expiresIn <= TimeSpan.Zero || expiresIn > TimeSpan.FromHours(1))
            return null;

        var encodedPath = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{configuration["Supabase:ProjectUrl"]?.TrimEnd('/')}/storage/v1/object/sign/{Uri.EscapeDataString(Bucket)}/{encodedPath}")
        {
            Content = JsonContent.Create(new { expiresIn = (long)expiresIn.TotalSeconds })
        };
        Authorize(request);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Storage signed URL request failed.");

        var payload = await response.Content.ReadFromJsonAsync<SignedUrlResponse>(cancellationToken);
        var signedUrl = payload?.SignedUrl?.Trim();
        logger.LogInformation("Supabase signed URL response parsed. FieldPresent={FieldPresent}, IsEmpty={IsEmpty}.", payload is not null, string.IsNullOrWhiteSpace(signedUrl));
        if (string.IsNullOrWhiteSpace(signedUrl))
            return null;
        var isHttpUrl = signedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || signedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        var schemeSeparator = signedUrl.IndexOf(':');
        var hasOtherScheme = schemeSeparator > 0;

        if (hasOtherScheme && !isHttpUrl)
        {
            logger.LogWarning("Supabase signed URL rejected because it contains an unsupported URI scheme.");
            throw new InvalidOperationException("Storage returned a signed URL with an unsupported scheme.");
        }

        if (isHttpUrl)
        {
            if (!Uri.TryCreate(signedUrl, UriKind.Absolute, out var absolute)
                || (absolute.Scheme != Uri.UriSchemeHttp && absolute.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException("Storage returned an invalid HTTP URL.");

            logger.LogInformation("Supabase signed URL accepted as an HTTP URL. FinalScheme={Scheme}.", absolute.Scheme);
            return absolute.ToString();
        }

        logger.LogInformation("Supabase signed URL handled as a relative path without absolute URI parsing.");
        var relative = signedUrl.TrimStart('/');
        if (relative.StartsWith("storage/v1/", StringComparison.OrdinalIgnoreCase))
            relative = relative["storage/v1/".Length..];
        var projectUrl = configuration["Supabase:ProjectUrl"]?.TrimEnd('/');
        if (!Uri.TryCreate(projectUrl, UriKind.Absolute, out var projectUri) || projectUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Supabase ProjectUrl must be an HTTPS URL.");

        var projectOrigin = projectUri.GetLeftPart(UriPartial.Authority);
        var finalUrl = new Uri(new Uri($"{projectOrigin}/storage/v1/"), relative).ToString();
        logger.LogInformation("Supabase signed URL accepted after relative resolution. FinalScheme={Scheme}.", Uri.UriSchemeHttps);
        return finalUrl;
    }
    public bool IsManagedPath(string? path, long testimonyId)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains("..", StringComparison.Ordinal) || path.Contains('\\'))
            return false;
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 3 && segments[0] == "testimonies" && segments[1] == testimonyId.ToString() && !string.IsNullOrWhiteSpace(segments[2]);
    }

    private sealed class SignedUrlResponse
    {
        [JsonPropertyName("signedURL")]
        public string? SignedUrl { get; init; }
    }
}
