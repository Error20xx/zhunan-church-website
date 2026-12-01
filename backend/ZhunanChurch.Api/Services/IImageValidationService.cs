namespace ZhunanChurch.Api.Services;

public sealed record ValidatedImage(string Extension, string ContentType, int Width, int Height);

public interface IImageValidationService
{
    Task<ValidatedImage> ValidateAsync(IFormFile file, CancellationToken cancellationToken);
}
