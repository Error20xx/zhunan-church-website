using System.ComponentModel.DataAnnotations;
using ZhunanChurch.Api.DTOs;

namespace ZhunanChurch.Api.Tests;

public sealed class TestimonyDtoValidationTests
{
    [Fact]
    public void ValidCreateRequestPassesAndPreservesNullableImage()
    {
        var request = Valid(); request.Image = null;
        Assert.Empty(Validate(request));
        Assert.Null(request.Image);
        Assert.False(request.Featured); Assert.False(request.IsPublished);
    }

    [Fact]
    public void RequiredAndWhitespaceFieldsAreRejected()
    {
        var request = Valid(); request.Title = " "; request.Excerpt = ""; request.Author = "\t";
        var names = Validate(request).SelectMany(x => x.MemberNames).ToHashSet();
        Assert.Contains(nameof(request.Title), names); Assert.Contains(nameof(request.Excerpt), names); Assert.Contains(nameof(request.Author), names);
    }

    [Theory]
    [InlineData("其他")]
    [InlineData("")]
    public void InvalidCategoryIsRejected(string category)
    {
        var request = Valid(); request.Category = category;
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Category)));
    }

    [Fact]
    public void DateOnlyDefaultIsRejectedAndValidDatePasses()
    {
        var request = Valid(); request.Date = default; Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Date)));
        request.Date = new DateOnly(2026, 11, 30); Assert.DoesNotContain(Validate(request), x => x.MemberNames.Contains(nameof(request.Date)));
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public void QueryPagingBoundariesAreValidated(int page, int pageSize)
    {
        var query = new TestimonyQueryParameters { Page = page, PageSize = pageSize };
        Assert.NotEmpty(Validate(query));
    }

    [Fact]
    public void QueryCategoryAndKeywordRulesAreValidated()
    {
        var invalid = new TestimonyQueryParameters { Category = "其他" };
        Assert.Contains(Validate(invalid), x => x.MemberNames.Contains(nameof(invalid.Category)));
        var valid = new TestimonyQueryParameters { Category = "得救", Keyword = new string('a', 100) };
        Assert.Empty(Validate(valid));
        valid.Keyword = new string('a', 101); Assert.Contains(Validate(valid), x => x.MemberNames.Contains(nameof(valid.Keyword)));
    }

    [Fact]
    public void ContentLengthAndImageLengthRulesMatchConstants()
    {
        var request = Valid(); request.Content = [new string('a', TestimonyWriteRequest.MaxContentParagraphLength + 1)];
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Content)));
        request.Content = ["內容"]; request.Image = new string('a', TestimonyWriteRequest.MaxImageLength + 1);
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Image)));
    }

    [Fact]
    public void PublicAndAdminDtoFieldsSupportImageCompatibilityAndPublishState()
    {
        var dto = new TestimonyDto { Id = 25, Image = "testimonies/25/a.webp", ImagePreviewUrl = "https://signed.example/image", IsPublished = false, Content = ["第一段", "第二段"], Date = new DateOnly(2026, 1, 2) };
        Assert.Equal("testimonies/25/a.webp", dto.Image); Assert.StartsWith("https://", dto.ImagePreviewUrl); Assert.False(dto.IsPublished); Assert.Equal(2, dto.Content.Length); Assert.Equal(new DateOnly(2026, 1, 2), dto.Date);
    }

    private static CreateTestimonyRequest Valid() => new() { Title = "標題", Excerpt = "摘要", Author = "作者", Category = "得救", Date = new DateOnly(2026, 11, 30), Content = ["內容"] };
    private static List<ValidationResult> Validate(object model) { var results = new List<ValidationResult>(); Validator.TryValidateObject(model, new ValidationContext(model), results, true); return results; }
}
