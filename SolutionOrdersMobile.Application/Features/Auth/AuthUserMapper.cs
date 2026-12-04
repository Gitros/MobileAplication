using SolutionOrdersMobile.Application.Features.Auth.DTOs;
using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.Application.Features.Auth;

internal static class AuthUserMapper
{
    public static AuthUserDto ToDto(User user) => new(
        user.Id,
        user.Email,
        user.Role.ToString(),
        user.CustomerId,
        user.Customer is null ? null : $"{user.Customer.FirstName} {user.Customer.LastName}");
}
