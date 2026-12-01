using System.ComponentModel.DataAnnotations;

namespace ZhunanChurch.Api.DTOs;

public sealed class TestimonyQueryParameters : IValidatableObject
{
    public const int DefaultPageSize = 6;
    public const int MaxPageSize = 50;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    [StringLength(TestimonyWriteRequest.MaxCategoryLength)]
    public string? Category { get; set; }

    public bool? Featured { get; set; }

    public bool? IsPublished { get; set; }

    [StringLength(100)]
    public string? Keyword { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Category) && !TestimonyWriteRequest.AllowedCategories.Contains(Category, StringComparer.Ordinal))
            yield return new ValidationResult("category 必須是得救、醫治或特會心得。", [nameof(Category)]);
    }
}
