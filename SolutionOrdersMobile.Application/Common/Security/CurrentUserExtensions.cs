using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;

namespace SolutionOrdersMobile.Application.Common.Security;

public static class CurrentUserExtensions
{
    /// <summary>Administrator ma dostęp do wszystkich klientów, klient tylko do siebie.</summary>
    public static void EnsureCanAccessCustomer(this ICurrentUserService user, int customerId)
    {
        if (user.IsAdmin) return;
        if (user.CustomerId != customerId)
            throw new ForbiddenAccessException();
    }

    /// <summary>Zwraca identyfikator klienta zalogowanego użytkownika albo rzuca 403, jeśli to nie klient.</summary>
    public static int GetRequiredCustomerId(this ICurrentUserService user) =>
        user.CustomerId ?? throw new ForbiddenAccessException("This action is available only for customer accounts.");
}
