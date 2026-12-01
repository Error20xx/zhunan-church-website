namespace ZhunanChurch.Api.DTOs;

public sealed class TestimonyStatisticsDto
{
    public int TotalCount { get; init; }
    public int PublishedCount { get; init; }
    public int DraftCount { get; init; }
    public int PublishedFeaturedCount { get; init; }
}
