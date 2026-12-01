namespace ZhunanChurch.Api.Models;

public sealed class Testimony
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public required string Excerpt { get; set; }
    public required string Author { get; set; }
    public required string Category { get; set; }
    public DateOnly Date { get; set; }
    public string? Image { get; set; }
    public bool Featured { get; set; }
    public required string[] Content { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
