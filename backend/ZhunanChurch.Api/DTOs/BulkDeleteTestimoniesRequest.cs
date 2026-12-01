using System.ComponentModel.DataAnnotations;

namespace ZhunanChurch.Api.DTOs;

public sealed class BulkDeleteTestimoniesRequest : IValidatableObject
{
    public long[] Ids { get; set; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Ids.Length is < 1 or > 50) yield return new ValidationResult("一次最多刪除 50 篇文章。", [nameof(Ids)]);
        if (Ids.Any(id => id <= 0)) yield return new ValidationResult("文章 ID 必須是正整數。", [nameof(Ids)]);
        if (Ids.Distinct().Count() != Ids.Length) yield return new ValidationResult("文章 ID 不可重複。", [nameof(Ids)]);
    }
}
