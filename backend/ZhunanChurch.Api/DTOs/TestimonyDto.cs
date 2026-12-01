using System.ComponentModel.DataAnnotations;

namespace ZhunanChurch.Api.DTOs;

public sealed class TestimonyDto
{
    public long Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Excerpt { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public string? Image { get; set; }
    public string? ImagePreviewUrl { get; set; }
    public bool Featured { get; init; }
    public string[] Content { get; init; } = [];
    public bool IsPublished { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
