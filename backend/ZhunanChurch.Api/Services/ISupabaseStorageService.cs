namespace ZhunanChurch.Api.Services;

public interface ISupabaseStorageService
{
    Task UploadAsync(string path, Stream content, string contentType, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
    Task<string?> CreateSignedUrlAsync(string path, long testimonyId, TimeSpan expiresIn, CancellationToken cancellationToken);
    bool IsManagedPath(string? path, long testimonyId);
}
