namespace ZhunanChurch.Api.DTOs;

public sealed class BulkDeleteTestimoniesResponse
{
    public int DeletedCount { get; init; }
    public long[] DeletedIds { get; init; } = [];
}
