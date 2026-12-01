using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZhunanChurch.Api.Controllers;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class TestimoniesControllerUnitTests
{
    private static TestimonyDto Published(long id = 1) => new()
    {
        Id = id, Title = "公開故事", Excerpt = "摘要", Author = "作者",
        Category = "得救", Date = new DateOnly(2026, 1, 1), Content = ["第一段"],
        IsPublished = true
    };

    [Fact]
    public async Task PublicList_ReturnsOkAndPagedItems()
    {
        var service = new FakeService { Published = new PagedResult<TestimonyDto> { Items = [Published()], Page = 1, PageSize = 6, TotalCount = 1, TotalPages = 1 } };
        var result = await new TestimoniesController(service).GetAll(new TestimonyQueryParameters(), CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var page = Assert.IsType<PagedResult<TestimonyDto>>(ok.Value);
        Assert.Single(page.Items);
        Assert.True(page.Items[0].IsPublished);
    }

    [Fact]
    public async Task PublicDetail_ReturnsOkForPublishedArticle()
    {
        var result = await new TestimoniesController(new FakeService { PublishedById = Published(3) }).GetById(3, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(3, Assert.IsType<TestimonyDto>(ok.Value).Id);
    }

    [Fact]
    public async Task PublicDetail_Returns404WhenServiceReturnsNull()
    {
        var result = await new TestimoniesController(new FakeService()).GetById(99, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task AdminCreate_Returns201AndLocationMetadata()
    {
        var dto = Published(10);
        var result = await new AdminTestimoniesController(new FakeService { Created = dto }).Create(new CreateTestimonyRequest(), CancellationToken.None);
        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(AdminTestimoniesController.GetById), created.ActionName);
        Assert.Equal(10L, created.RouteValues!["id"]);
        Assert.Same(dto, created.Value);
    }

    [Fact]
    public async Task AdminCreate_MapsFeaturedLimitTo409()
    {
        var result = await new AdminTestimoniesController(new FakeService { CreateException = new FeaturedLimitExceededException() }).Create(new CreateTestimonyRequest(), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task AdminUpdate_ReturnsOkAnd404AsAppropriate()
    {
        var service = new FakeService { Updated = Published(5) };
        var ok = await new AdminTestimoniesController(service).Update(5, new UpdateTestimonyRequest(), CancellationToken.None);
        Assert.Equal(5L, Assert.IsType<TestimonyDto>(Assert.IsType<OkObjectResult>(ok.Result).Value).Id);
        service.Updated = null;
        var missing = await new AdminTestimoniesController(service).Update(6, new UpdateTestimonyRequest(), CancellationToken.None);
        Assert.IsType<NotFoundResult>(missing.Result);
    }

    [Fact]
    public async Task AdminDelete_Returns204Or404()
    {
        var service = new FakeService { DeleteResult = true };
        Assert.IsType<NoContentResult>(await new AdminTestimoniesController(service).Delete(1, CancellationToken.None));
        service.DeleteResult = false;
        Assert.IsType<NotFoundResult>(await new AdminTestimoniesController(service).Delete(2, CancellationToken.None));
    }

    private sealed class FakeService : ITestimonyService
    {
        public PagedResult<TestimonyDto> Published { get; init; } = new();
        public TestimonyDto? PublishedById { get; init; }
        public TestimonyDto? Created { get; init; }
        public TestimonyDto? Updated { get; set; }
        public bool DeleteResult { get; set; }
        public Exception? CreateException { get; init; }
        public Task<PagedResult<TestimonyDto>> GetPublishedAsync(TestimonyQueryParameters q, CancellationToken c) => Task.FromResult(Published);
        public Task<TestimonyDto?> GetPublishedByIdAsync(long id, CancellationToken c) => Task.FromResult(PublishedById);
        public Task<PagedResult<TestimonyDto>> GetAdminAsync(TestimonyQueryParameters q, CancellationToken c) => Task.FromResult(new PagedResult<TestimonyDto>());
        public Task<TestimonyStatisticsDto> GetStatisticsAsync(CancellationToken c) => Task.FromResult(new TestimonyStatisticsDto());
        public Task<TestimonyDto?> GetAdminByIdAsync(long id, CancellationToken c) => Task.FromResult(Updated);
        public Task<TestimonyDto> CreateAsync(CreateTestimonyRequest r, CancellationToken c) => CreateException is not null ? Task.FromException<TestimonyDto>(CreateException) : Task.FromResult(Created ?? Published());
        public Task<TestimonyDto?> UpdateAsync(long id, UpdateTestimonyRequest r, CancellationToken c) => Task.FromResult(Updated);
        public Task<string?> GetImagePathAsync(long id, CancellationToken c) => Task.FromResult<string?>(null);
        public Task<TestimonyDto?> SetImagePathAsync(long id, string? path, CancellationToken c) => Task.FromResult<TestimonyDto?>(null);
        public Task<bool> DeleteAsync(long id, CancellationToken c) => Task.FromResult(DeleteResult);
        public Task<BulkDeleteTestimoniesResponse?> BulkDeleteAsync(BulkDeleteTestimoniesRequest r, CancellationToken c) => Task.FromResult<BulkDeleteTestimoniesResponse?>(null);
    }
}
