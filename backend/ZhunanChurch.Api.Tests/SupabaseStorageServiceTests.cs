using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class SupabaseStorageServiceTests
{
    [Fact]
    public async Task SignedUrlUsesApikeyAndReturnsAbsoluteUrl()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { signedURL = "/object/sign/testimony-images/testimonies/7/a.png?token=x" }) });
        var service = Create(handler);
        var result = await service.CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);
        Assert.Contains("/storage/v1/object/sign/testimony-images", result);
        Assert.True(handler.LastRequest!.Headers.Contains("apikey"));
        Assert.False(handler.LastRequest.Headers.Authorization?.Scheme == "Bearer" && handler.LastRequest.Headers.Authorization.Parameter?.StartsWith("sb_secret_") == true);
    }

    [Fact]
    public async Task RelativeSignedUrlDoesNotBecomeFileUrl()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = "object/sign/testimony-images/testimonies/7/a.png?token=kept" })
        });

        var result = await Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.StartsWith("https://example.supabase.co/storage/v1/object/sign/testimony-images/", result);
        Assert.Contains("token=kept", result);
        Assert.DoesNotContain("file:", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SlashPrefixedRelativeSignedUrlKeepsQueryString()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = "/object/sign/testimony-images/testimonies/7/a.png?token=one&expires=two" })
        });

        var result = await Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Equal("https://example.supabase.co/storage/v1/object/sign/testimony-images/testimonies/7/a.png?token=one&expires=two", result);
    }

    [Fact]
    public async Task HttpsSignedUrlIsReturnedWithoutReencoding()
    {
        const string signedUrl = "https://example.supabase.co/storage/v1/object/sign/testimony-images/testimonies/7/a.png?token=one%2Ftwo&expires=two";
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = signedUrl })
        });

        var result = await Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Equal(signedUrl, result);
    }

    [Fact]
    public async Task StoragePrefixedRelativeSignedUrlDoesNotDuplicateStoragePath()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = "/storage/v1/object/sign/testimony-images/testimonies/7/a.png?token=kept" })
        });

        var result = await Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Equal("https://example.supabase.co/storage/v1/object/sign/testimony-images/testimonies/7/a.png?token=kept", result);
        Assert.DoesNotContain("storage/v1/storage/v1", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HttpSignedUrlIsReturnedWithoutReencoding()
    {
        const string signedUrl = "http://example.supabase.co/storage/v1/object/sign/testimony-images/testimonies/7/a.png?token=kept";
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = signedUrl })
        });

        var result = await Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Equal(signedUrl, result);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,abc")]
    public async Task OtherSchemesAreRejected(string signedUrl)
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = signedUrl })
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task UnsupportedSignedUrlSchemeIsRejected()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { signedURL = "file:///object/sign/testimony-images/testimonies/7/a.png?token=x" })
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(handler).CreateSignedUrlAsync("testimonies/7/a.png", 7, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task RejectsPathTraversalWithoutRequest()
    {
        var handler = new RecordingHandler(_ => throw new InvalidOperationException());
        var result = await Create(handler).CreateSignedUrlAsync("testimonies/8/../7/a.png", 8, TimeSpan.FromHours(1), CancellationToken.None);
        Assert.Null(result); Assert.Null(handler.LastRequest);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task StorageErrorsAreSurfaced(HttpStatusCode status)
    {
        var service = Create(new RecordingHandler(_ => new HttpResponseMessage(status)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task InvalidJsonResponseIsRejected()
    {
        var service = Create(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("not-json") }));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => service.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task EmptyOrMissingSignedUrlReturnsNull()
    {
        var empty = Create(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("") }));
        var missing = Create(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { other = "value" }) }));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => empty.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
        Assert.Null(await missing.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task NetworkFailureAndTimeoutArePropagatedWithoutSecret()
    {
        var network = Create(new RecordingHandler(_ => throw new HttpRequestException("offline")));
        await Assert.ThrowsAsync<HttpRequestException>(() => network.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
        var timeout = Create(new RecordingHandler(_ => throw new TaskCanceledException("timeout")));
        await Assert.ThrowsAsync<TaskCanceledException>(() => timeout.CreateSignedUrlAsync("testimonies/1/a.png", 1, TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Fact]
    public async Task UploadAndDeleteUseApikeyOnly()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var service = Create(handler);
        await service.UploadAsync("testimonies/1/a.png", new MemoryStream([1, 2]), "image/png", CancellationToken.None);
        Assert.True(handler.LastRequest!.Headers.Contains("apikey"));
        Assert.Null(handler.LastRequest.Headers.Authorization);
        await service.DeleteAsync("testimonies/1/a.png", CancellationToken.None);
    }

    [Fact]
    public async Task DeleteUsesCorrectBucketPathAndHttpMethod()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var service = Create(handler);

        await service.DeleteAsync("testimonies/25/0123456789abcdef0123456789abcdef.webp", CancellationToken.None);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Delete, handler.LastRequest!.Method);
        Assert.Equal("https://example.supabase.co/storage/v1/object/testimony-images/testimonies/25/0123456789abcdef0123456789abcdef.webp", handler.LastRequest.RequestUri!.ToString());
        Assert.True(handler.LastRequest.Headers.Contains("apikey"));
        Assert.Null(handler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task DeleteTreatsNotFoundAsAlreadyCleaned()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        await Create(handler).DeleteAsync("testimonies/25/0123456789abcdef0123456789abcdef.webp", CancellationToken.None);
    }

    [Fact]
    public async Task DeleteSurfacesStorageErrorStatus()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(handler).DeleteAsync("testimonies/25/0123456789abcdef0123456789abcdef.webp", CancellationToken.None));
    }

    private static SupabaseStorageService Create(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Supabase:ProjectUrl"] = "https://example.supabase.co", ["Supabase:StorageBucket"] = "testimony-images", ["Supabase:ServiceRoleKey"] = "sb_secret_test" }).Build();
        return new SupabaseStorageService(client, config, NullLogger<SupabaseStorageService>.Instance);
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) { LastRequest = request; return Task.FromResult(responder(request)); }
    }
}
