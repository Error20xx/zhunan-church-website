using Microsoft.AspNetCore.Authorization;

namespace ZhunanChurch.Api.Auth;

public sealed class AdminRequirement : IAuthorizationRequirement;

public sealed class AdminAuthorizationHandler(IConfiguration configuration) : AuthorizationHandler<AdminRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        var subject = context.User.FindFirst("sub")?.Value;
        var configuredIds = configuration.GetSection("Supabase:AdminUserIds").Get<string[]>() ?? [];
        if (Guid.TryParse(subject, out var subjectId) && configuredIds.Any(value => Guid.TryParse(value, out var id) && id == subjectId))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
