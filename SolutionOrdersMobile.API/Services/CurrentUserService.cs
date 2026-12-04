using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Infrastructure.Identity;

namespace SolutionOrdersMobile.API.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

    private System.Security.Claims.ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId => ParseInt(AppClaimTypes.UserId);

    public int? CustomerId => ParseInt(AppClaimTypes.CustomerId);

    public bool IsAdmin => Principal?.IsInRole(nameof(UserRole.Admin)) == true;

    private int? ParseInt(string claimType) =>
        int.TryParse(Principal?.FindFirst(claimType)?.Value, out var value) ? value : null;
}
