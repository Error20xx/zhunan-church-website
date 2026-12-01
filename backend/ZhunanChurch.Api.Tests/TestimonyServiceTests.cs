using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ZhunanChurch.Api.Data;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Models;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class TestimonyServiceTests
{
    [Fact]
    public async Task PublishedFeaturedQueryExcludesFeaturedDraftsAndPreservesCount()
    {
        await using var db = CreateDb();
        var published = Item(1, "公開精選", "得救", true); published.Featured = true;
        var draft = Item(2, "草稿精選", "得救", false); draft.Featured = true;
        db.Testimonies.AddRange(published, draft);
        await db.SaveChangesAsync();
        var result = await Create(db).GetPublishedAsync(new TestimonyQueryParameters { Featured = true, Page = 1, PageSize = 10 }, CancellationToken.None);
        Assert.Single(result.Items);
        Assert.Equal(1, result.Items[0].Id);
        Assert.Equal(1, result.TotalCount);
        Assert.All(result.Items, item => Assert.True(item.IsPublished));
    }
    [Fact]
    public async Task PublishedQueriesExcludeDraftsAndSupportFiltersAndPaging()
    {
        await using var db = CreateDb(); db.Testimonies.AddRange(Item(1, "救恩故事", "得救", true), Item(2, "醫治故事", "醫治", true), Item(3, "草稿", "得救", false)); await db.SaveChangesAsync();
        var service = Create(db); var result = await service.GetPublishedAsync(new TestimonyQueryParameters { Page = 1, PageSize = 1, Category = "得救" }, CancellationToken.None);
        Assert.Equal(1, result.TotalCount); Assert.Single(result.Items); Assert.Equal(1, result.Items[0].Id); Assert.Equal(1, result.TotalPages);
        Assert.Null(await service.GetPublishedByIdAsync(3, CancellationToken.None)); Assert.Null(await service.GetPublishedByIdAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task CreateUpdateAndDeleteAffectOnlyTarget()
    {
        await using var db = CreateDb(); db.Testimonies.Add(Item(1, "原文", "得救", true)); await db.SaveChangesAsync(); var service = Create(db);
        var created = await service.CreateAsync(new CreateTestimonyRequest { Title = "新增", Excerpt = "摘要", Author = "作者", Category = "醫治", Date = new DateOnly(2026, 1, 1), Content = ["段落"], Image = null }, CancellationToken.None);
        Assert.Equal("新增", created.Title); Assert.Null(created.Image);
        var updated = await service.UpdateAsync(created.Id, new UpdateTestimonyRequest { Title = "修改", Excerpt = "摘要", Author = "作者", Category = "特會心得", Date = new DateOnly(2026, 1, 2), Content = ["新段落"], Image = "https://example.com/a.jpg" }, CancellationToken.None);
        Assert.Equal("修改", updated!.Title); Assert.Equal("https://example.com/a.jpg", updated.Image); Assert.Equal("原文", (await db.Testimonies.FindAsync(1L))!.Title);
        Assert.True(await service.DeleteAsync(created.Id, CancellationToken.None)); Assert.NotNull(await db.Testimonies.FindAsync(1L)); Assert.False(await service.DeleteAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task ManagedPathGetsSignedUrlAndDuplicatePathsAreSignedOnce()
    {
        await using var db = CreateDb(); db.Testimonies.AddRange(Item(1, "A", "得救", true, "testimonies/1/a.png"), Item(2, "B", "得救", true, "testimonies/1/a.png")); await db.SaveChangesAsync(); var storage = new FakeStorage(); var result = await Create(db, storage).GetPublishedAsync(new TestimonyQueryParameters { PageSize = 10 }, CancellationToken.None);
        Assert.All(result.Items, x => Assert.Equal("https://signed.example/a", x.Image)); Assert.Equal(1, storage.SignCount);
    }

    [Fact]
    public async Task SigningFailureUsesNullFallbackWithoutFailingArticleQuery()
    {
        await using var db = CreateDb(); db.Testimonies.Add(Item(1, "A", "得救", true, "testimonies/1/a.png")); await db.SaveChangesAsync(); var storage = new FakeStorage { ThrowOnSign = true }; var result = await Create(db, storage).GetPublishedAsync(new TestimonyQueryParameters { PageSize = 10 }, CancellationToken.None);
        Assert.Single(result.Items); Assert.Null(result.Items[0].Image);
    }

    [Fact]
    public async Task ExternalAndRelativeImagesRemainUnchanged()
    {
        await using var db = CreateDb(); db.Testimonies.AddRange(Item(1, "A", "得救", true, "https://example.com/a.jpg"), Item(2, "B", "得救", true, "/images/b.jpg")); await db.SaveChangesAsync(); var result = await Create(db).GetPublishedAsync(new TestimonyQueryParameters { PageSize = 10 }, CancellationToken.None);
        Assert.Contains(result.Items, x => x.Image == "https://example.com/a.jpg"); Assert.Contains(result.Items, x => x.Image == "/images/b.jpg");
    }

    private static AppDbContext CreateDb() => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static TestimonyService Create(AppDbContext db, FakeStorage? storage = null) => new(db, storage ?? new FakeStorage(), NullLogger<TestimonyService>.Instance);
    private static Testimony Item(long id, string title, string category, bool published, string? image = null) => new() { Id = id, Title = title, Excerpt = "摘要", Author = "作者", Category = category, Date = new DateOnly(2026, 1, 1), Image = image, Featured = false, Content = ["內容"], IsPublished = published, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
    private sealed class FakeStorage : ISupabaseStorageService
    { public int SignCount { get; private set; } public bool ThrowOnSign { get; init; } public Task UploadAsync(string p, Stream s, string c, CancellationToken t)=>Task.CompletedTask; public Task DeleteAsync(string p,CancellationToken t)=>Task.CompletedTask; public bool IsManagedPath(string? p,long id)=>p is not null&&p.StartsWith("testimonies/",StringComparison.Ordinal); public Task<string?> CreateSignedUrlAsync(string p,long id,TimeSpan e,CancellationToken t){SignCount++;if(ThrowOnSign)throw new InvalidOperationException("sign failed");return Task.FromResult<string?>("https://signed.example/a");} }
}
