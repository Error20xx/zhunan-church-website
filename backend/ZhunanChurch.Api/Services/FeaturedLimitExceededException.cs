namespace ZhunanChurch.Api.Services;

public sealed class FeaturedLimitExceededException : Exception
{
    public FeaturedLimitExceededException() : base("精選見證文章最多只能有 3 篇，請先取消其他文章的精選狀態。") { }
}
