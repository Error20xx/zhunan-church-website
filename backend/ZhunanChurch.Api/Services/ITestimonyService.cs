using ZhunanChurch.Api.DTOs;

namespace ZhunanChurch.Api.Services;

public interface ITestimonyService
{
    Task<PagedResult<TestimonyDto>> GetPublishedAsync(TestimonyQueryParameters query, CancellationToken cancellationToken);
    Task<TestimonyDto?> GetPublishedByIdAsync(long id, CancellationToken cancellationToken);
    Task<PagedResult<TestimonyDto>> GetAdminAsync(TestimonyQueryParameters query, CancellationToken cancellationToken);
    Task<TestimonyStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken);
    Task<TestimonyDto?> GetAdminByIdAsync(long id, CancellationToken cancellationToken);
    Task<TestimonyDto> CreateAsync(CreateTestimonyRequest request, CancellationToken cancellationToken);
    Task<TestimonyDto?> UpdateAsync(long id, UpdateTestimonyRequest request, CancellationToken cancellationToken);
    Task<string?> GetImagePathAsync(long id, CancellationToken cancellationToken);
    Task<TestimonyDto?> SetImagePathAsync(long id, string? path, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken);
    Task<BulkDeleteTestimoniesResponse?> BulkDeleteAsync(BulkDeleteTestimoniesRequest request, CancellationToken cancellationToken);
}
