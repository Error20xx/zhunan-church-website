using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using ZhunanChurch.Api.Controllers;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class AdminTestimonyImagesControllerTests
{
    [Fact]
    public async Task UploadUpdatesImageAndDeletesOnlyOwnedOldObject()
    {
        var service = new FakeTestimonies { Path = "testimonies/7/old.png", Updated = new TestimonyDto { Id = 7 } };
        var storage = new FakeStorage();
        var controller = Create(service, storage);
        var file = File();
        var result = await controller.Upload(7, file, CancellationToken.None);
        Assert.IsType<OkObjectResult>(result);
        Assert.Contains("testimonies/7/", storage.UploadedPath);
        Assert.Equal("testimonies/7/old.png", storage.DeletedPath);
        Assert.StartsWith("testimonies/7/", service.Path);
    }

    [Fact]
    public async Task UploadFailureDoesNotUpdateDatabaseAndCleansNewObject()
    {
        var service = new FakeTestimonies { Path = "testimonies/7/old.png", Updated = new TestimonyDto { Id = 7 } };
        var storage = new FakeStorage { UploadException = new InvalidOperationException("upload") };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(service, storage).Upload(7, File(), CancellationToken.None));
        Assert.Equal("testimonies/7/old.png", service.Path);
        Assert.NotNull(storage.DeletedPath);
    }

    [Fact]
    public async Task UploadDatabaseFailureStillAttemptsCleanupWhenCleanupFails()
    {
        var service = new FakeTestimonies { Path = "testimonies/7/old.png", ReturnNullOnSet = true };
        var storage = new FakeStorage { DeleteException = new InvalidOperationException("cleanup failed") };
        var result = await Create(service, storage).Upload(7, File(), CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        Assert.NotNull(storage.UploadedPath);
        Assert.Equal(storage.UploadedPath, storage.DeletedPath);
        Assert.Equal("testimonies/7/old.png", service.Path);
    }

    [Fact]
    public async Task UploadKeepsNewImageWhenOldImageCleanupFails()
    {
        var service = new FakeTestimonies { Path = "testimonies/7/old.png", Updated = new TestimonyDto { Id = 7 } };
        var storage = new FakeStorage { DeleteException = new InvalidOperationException("old cleanup failed") };
        var result = await Create(service, storage).Upload(7, File(), CancellationToken.None);
        Assert.IsType<OkObjectResult>(result);
        Assert.StartsWith("testimonies/7/", service.Path);
        Assert.Equal("testimonies/7/old.png", storage.DeletedPath);
    }

    [Theory]
    [InlineData("https://example.com/image.png")]
    [InlineData("/legacy/image.png")]
    [InlineData(null)]
    public async Task DeleteRejectsExternalRelativeOrNullImage(string? path)
    {
        var storage = new FakeStorage();
        var result = await Create(new FakeTestimonies { Path = path }, storage).Delete(7, CancellationToken.None);
        if (path is null) Assert.IsType<NotFoundResult>(result); else Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(storage.DeletedPath);
    }

    [Fact]
    public async Task DeleteCannotRemoveAnotherTestimonysObject()
    {
        var storage = new FakeStorage();
        var result = await Create(new FakeTestimonies { Path = "testimonies/8/other.png" }, storage).Delete(7, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(storage.DeletedPath);
    }

    [Fact]
    public async Task DeleteDatabaseUpdateFailureDoesNotDeleteStorageObject()
    {
        var storage = new FakeStorage();
        var service = new FakeTestimonies { Path = "testimonies/7/old.png", ReturnNullOnSet = true };
        var result = await Create(service, storage).Delete(7, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        Assert.Null(storage.DeletedPath);
        Assert.Equal("testimonies/7/old.png", service.Path);
    }

    [Fact]
    public async Task DeleteStorageFailureKeepsDatabaseCleared()
    {
        var storage = new FakeStorage { DeleteException = new InvalidOperationException("storage unavailable") };
        var service = new FakeTestimonies { Path = "testimonies/7/old.png" };
        var result = await Create(service, storage).Delete(7, CancellationToken.None);
        Assert.IsType<NoContentResult>(result);
        Assert.Null(service.Path);
        Assert.Equal("testimonies/7/old.png", storage.DeletedPath);
    }

    private static AdminTestimonyImagesController Create(FakeTestimonies service, FakeStorage storage) => new(service, new FakeValidator(), storage, NullLogger<AdminTestimonyImagesController>.Instance);
    private static IFormFile File() { var file = new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "file", "new.png") { Headers = new HeaderDictionary() }; file.Headers["Content-Type"] = "image/png"; return file; }

    private sealed class FakeValidator : IImageValidationService
    { public Task<ValidatedImage> ValidateAsync(IFormFile file, CancellationToken ct) => Task.FromResult(new ValidatedImage("png", "image/png", 1, 1)); }
    private sealed class FakeStorage : ISupabaseStorageService
    {
        public string? UploadedPath { get; private set; } public string? DeletedPath { get; private set; } public Exception? UploadException { get; init; } public Exception? DeleteException { get; init; }
        public Task UploadAsync(string path, Stream content, string contentType, CancellationToken ct) { if (UploadException is not null) throw UploadException; UploadedPath = path; return Task.CompletedTask; }
        public Task DeleteAsync(string path, CancellationToken ct) { DeletedPath = path; if (DeleteException is not null) throw DeleteException; return Task.CompletedTask; }
        public Task<string?> CreateSignedUrlAsync(string path, long id, TimeSpan expiry, CancellationToken ct) => Task.FromResult<string?>(null);
        public bool IsManagedPath(string? path, long id) => path is not null && path.StartsWith($"testimonies/{id}/", StringComparison.Ordinal) && !path.Contains("..");
    }
    private sealed class FakeTestimonies : ITestimonyService
    {
        public string? Path { get; set; } public TestimonyDto? Updated { get; init; } public bool ReturnNullOnSet { get; init; }
        public Task<string?> GetImagePathAsync(long id, CancellationToken ct) => Task.FromResult(Path);
        public Task<TestimonyDto?> GetAdminByIdAsync(long id, CancellationToken ct) => Task.FromResult<TestimonyDto?>(Updated ?? new TestimonyDto { Id = id });
        public Task<TestimonyDto?> SetImagePathAsync(long id, string? path, CancellationToken ct) { if (ReturnNullOnSet) return Task.FromResult<TestimonyDto?>(null); Path = path; return Task.FromResult<TestimonyDto?>(Updated ?? new TestimonyDto { Id = id }); }
        public Task<PagedResult<TestimonyDto>> GetPublishedAsync(TestimonyQueryParameters q, CancellationToken c) => throw new NotImplementedException();
        public Task<TestimonyDto?> GetPublishedByIdAsync(long id, CancellationToken c) => throw new NotImplementedException();
        public Task<PagedResult<TestimonyDto>> GetAdminAsync(TestimonyQueryParameters q, CancellationToken c) => throw new NotImplementedException();
        public Task<TestimonyStatisticsDto> GetStatisticsAsync(CancellationToken c) => throw new NotImplementedException();
        public Task<TestimonyDto> CreateAsync(CreateTestimonyRequest r, CancellationToken c) => throw new NotImplementedException();
        public Task<TestimonyDto?> UpdateAsync(long id, UpdateTestimonyRequest r, CancellationToken c) => throw new NotImplementedException();
        public Task<bool> DeleteAsync(long id, CancellationToken c) => throw new NotImplementedException();
        public Task<BulkDeleteTestimoniesResponse?> BulkDeleteAsync(BulkDeleteTestimoniesRequest r, CancellationToken c) => throw new NotImplementedException();
    }
}
