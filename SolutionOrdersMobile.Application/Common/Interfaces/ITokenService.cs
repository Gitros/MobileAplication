using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.Application.Common.Interfaces;

public record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateToken(User user);
}
