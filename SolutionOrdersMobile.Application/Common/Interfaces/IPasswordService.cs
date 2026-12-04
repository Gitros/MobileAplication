using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.Application.Common.Interfaces;

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
