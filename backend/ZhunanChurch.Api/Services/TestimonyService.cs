using Microsoft.EntityFrameworkCore;
using ZhunanChurch.Api.Data;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Models;

namespace ZhunanChurch.Api.Services;

public sealed class TestimonyService(AppDbContext db, ISupabaseStorageService storage, ILogger<TestimonyService> logger) : ITestimonyService
{
    public Task<PagedResult<TestimonyDto>> GetPublishedAsync(TestimonyQueryParameters query, CancellationToken cancellationToken)
    {
        var source = db.Testimonies
            .AsNoTracking()
            .Where(item => item.IsPublished);

        return QueryAsync(source, query, cancellationToken, true);
    }

    public async Task<TestimonyDto?> GetPublishedByIdAsync(long id, CancellationToken cancellationToken)
    {
        var item = await Project(db.Testimonies
            .AsNoTracking()
            .Where(item => item.IsPublished && item.Id == id))
            .SingleOrDefaultAsync(cancellationToken);
        if (item is not null) await ApplySignedUrlsAsync([item], cancellationToken, true);
        return item;
    }

    public Task<PagedResult<TestimonyDto>> GetAdminAsync(TestimonyQueryParameters query, CancellationToken cancellationToken)
    {
        return QueryAsync(db.Testimonies.AsNoTracking(), query, cancellationToken, false);
    }

    public async Task<TestimonyStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken)
    {
        var total = await db.Testimonies.CountAsync(cancellationToken);
        var published = await db.Testimonies.CountAsync(item => item.IsPublished, cancellationToken);
        var featured = await db.Testimonies.CountAsync(item => item.IsPublished && item.Featured, cancellationToken);
        return new TestimonyStatisticsDto { TotalCount = total, PublishedCount = published, DraftCount = total - published, PublishedFeaturedCount = featured };
    }

    public async Task<TestimonyDto?> GetAdminByIdAsync(long id, CancellationToken cancellationToken)
    {
        var item = await Project(db.Testimonies
            .AsNoTracking()
            .Where(item => item.Id == id))
            .SingleOrDefaultAsync(cancellationToken);
        if (item is not null) await ApplySignedUrlsAsync([item], cancellationToken, false);
        return item;
    }

    public async Task<TestimonyDto> CreateAsync(CreateTestimonyRequest request, CancellationToken cancellationToken)
    {
        if (request.Featured && await db.Testimonies.CountAsync(item => item.Featured, cancellationToken) >= 3)
            throw new FeaturedLimitExceededException();
        var now = DateTime.UtcNow;
        var entity = new Testimony
        {
            Title = request.Title.Trim(),
            Excerpt = request.Excerpt.Trim(),
            Author = request.Author.Trim(),
            Category = request.Category,
            Date = request.Date,
            Image = string.IsNullOrWhiteSpace(request.Image) ? null : request.Image.Trim(),
            Featured = request.Featured,
            Content = request.Content.Select(paragraph => paragraph.Trim()).ToArray(),
            IsPublished = request.IsPublished,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Testimonies.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public async Task<TestimonyDto?> UpdateAsync(long id, UpdateTestimonyRequest request, CancellationToken cancellationToken)
    {
        var entity = await db.Testimonies.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (entity is null)
            return null;
        if (request.Featured && !entity.Featured && await db.Testimonies.CountAsync(item => item.Featured, cancellationToken) >= 3)
            throw new FeaturedLimitExceededException();

        entity.Title = request.Title.Trim();
        entity.Excerpt = request.Excerpt.Trim();
        entity.Author = request.Author.Trim();
        entity.Category = request.Category;
        entity.Date = request.Date;
        entity.Image = string.IsNullOrWhiteSpace(request.Image) ? null : request.Image.Trim();
        entity.Featured = request.Featured;
        entity.Content = request.Content.Select(paragraph => paragraph.Trim()).ToArray();
        entity.IsPublished = request.IsPublished;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public Task<string?> GetImagePathAsync(long id, CancellationToken cancellationToken) => db.Testimonies.Where(x => x.Id == id).Select(x => x.Image).SingleOrDefaultAsync(cancellationToken);
    public async Task<TestimonyDto?> SetImagePathAsync(long id, string? path, CancellationToken cancellationToken)
    {
        var entity = await db.Testimonies.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;
        entity.Image = path; entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken); return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var entity = await db.Testimonies.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (entity is null)
            return false;

        db.Testimonies.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<BulkDeleteTestimoniesResponse?> BulkDeleteAsync(BulkDeleteTestimoniesRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entities = await db.Testimonies.Where(item => request.Ids.Contains(item.Id)).ToListAsync(cancellationToken);
        if (entities.Count != request.Ids.Length) return null;
        db.Testimonies.RemoveRange(entities);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new BulkDeleteTestimoniesResponse { DeletedCount = entities.Count, DeletedIds = entities.Select(item => item.Id).ToArray() };
    }

    private async Task<PagedResult<TestimonyDto>> QueryAsync(
        IQueryable<Testimony> source,
        TestimonyQueryParameters query,
        CancellationToken cancellationToken,
        bool replaceImage)
    {
        if (!string.IsNullOrWhiteSpace(query.Category))
            source = source.Where(item => item.Category == query.Category);

        if (query.Featured.HasValue)
            source = source.Where(item => item.Featured == query.Featured.Value);

        if (query.IsPublished.HasValue)
            source = source.Where(item => item.IsPublished == query.IsPublished.Value);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = $"%{query.Keyword.Trim()}%";
            source = source.Where(item =>
                EF.Functions.ILike(item.Title, keyword) ||
                EF.Functions.ILike(item.Excerpt, keyword) ||
                EF.Functions.ILike(item.Author, keyword));
        }

        var totalCount = await source.CountAsync(cancellationToken);
        var items = await Project(source)
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        await ApplySignedUrlsAsync(items, cancellationToken, replaceImage);

        return new PagedResult<TestimonyDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    private async Task ApplySignedUrlsAsync(IReadOnlyList<TestimonyDto> items, CancellationToken cancellationToken, bool replaceImage)
    {
        var paths = items.Where(item => storage.IsManagedPath(item.Image, item.Id))
            .Select(item => item.Image!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (paths.Length == 0) return;

        var signed = new System.Collections.Concurrent.ConcurrentDictionary<string, string?>(StringComparer.Ordinal);
        await Task.WhenAll(paths.Select(async path =>
        {
            try
            {
                signed[path] = await storage.CreateSignedUrlAsync(path, ParseTestimonyId(path), TimeSpan.FromHours(1), cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                logger.LogWarning("Unable to create a signed image URL for a testimony image: {Reason}", exception.Message);
                signed[path] = null;
            }
        }));

        foreach (var item in items.Where(item => item.Image is not null && signed.ContainsKey(item.Image)))
        {
            item.ImagePreviewUrl = signed[item.Image!];
            if (replaceImage) item.Image = signed[item.Image!];
        }
    }

    private static long ParseTestimonyId(string path)
    {
        var segment = path.Split('/', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
        return long.TryParse(segment, out var id) ? id : -1;
    }

    private static IQueryable<TestimonyDto> Project(IQueryable<Testimony> query)
    {
        return query.Select(item => new TestimonyDto
        {
            Id = item.Id,
            Title = item.Title,
            Excerpt = item.Excerpt,
            Author = item.Author,
            Category = item.Category,
            Date = item.Date,
            Image = item.Image,
            Featured = item.Featured,
            Content = item.Content,
            IsPublished = item.IsPublished,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt
        });
    }

    private static TestimonyDto ToDto(Testimony item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Excerpt = item.Excerpt,
        Author = item.Author,
        Category = item.Category,
        Date = item.Date,
        Image = item.Image,
        Featured = item.Featured,
        Content = item.Content,
        IsPublished = item.IsPublished,
        CreatedAt = item.CreatedAt,
        UpdatedAt = item.UpdatedAt
    };
}
