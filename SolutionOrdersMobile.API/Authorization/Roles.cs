using SolutionOrdersMobile.Domain.Enums;

namespace SolutionOrdersMobile.API.Authorization;

public static class Roles
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Customer = nameof(UserRole.Customer);
}
