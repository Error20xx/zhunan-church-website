using System.ComponentModel.DataAnnotations;

namespace ZhunanChurch.Api.DTOs;

public abstract class TestimonyWriteRequest : IValidatableObject
{
    public const int MaxTitleLength = 200;
    public const int MaxExcerptLength = 1000;
    public const int MaxAuthorLength = 100;
    public const int MaxCategoryLength = 20;
    public const int MaxContentParagraphLength = 10_000;
    public const int MaxImageLength = 2_048;
    public static readonly string[] AllowedCategories = ["\u5f97\u6551", "\u91ab\u6cbb", "\u7279\u6703\u5fc3\u5f97"];

    [Required, StringLength(MaxTitleLength)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(MaxExcerptLength)]
    public string Excerpt { get; set; } = string.Empty;

    [Required, StringLength(MaxAuthorLength)]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(MaxCategoryLength)]
    public string Category { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    [StringLength(MaxImageLength)]
    public string? Image { get; set; }

    public bool Featured { get; set; }
    public string[] Content { get; set; } = [];
    public bool IsPublished { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Title))
            yield return new ValidationResult("title 不可為空白。", [nameof(Title)]);
        if (string.IsNullOrWhiteSpace(Excerpt))
            yield return new ValidationResult("excerpt 不可為空白。", [nameof(Excerpt)]);
        if (string.IsNullOrWhiteSpace(Author))
            yield return new ValidationResult("author 不可為空白。", [nameof(Author)]);
        if (!AllowedCategories.Contains(Category, StringComparer.Ordinal))
            yield return new ValidationResult("category 必須是得救、醫治或特會心得。", [nameof(Category)]);
        if (Date == default)
            yield return new ValidationResult("date 必須是有效日期。", [nameof(Date)]);
        if (Content is null || Content.Length == 0 || Content.Any(string.IsNullOrWhiteSpace))
            yield return new ValidationResult("content 至少需要一段非空白文字，且不可包含空白段落。", [nameof(Content)]);
        if (Content?.Any(paragraph => paragraph.Length > MaxContentParagraphLength) == true)
            yield return new ValidationResult($"content 每段不可超過 {MaxContentParagraphLength} 字。", [nameof(Content)]);
    }
}
