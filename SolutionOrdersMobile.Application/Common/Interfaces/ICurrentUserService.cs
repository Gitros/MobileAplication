namespace SolutionOrdersMobile.Application.Common.Interfaces;

/// <summary>Zalogowany użytkownik bieżącego żądania (dane z tokena JWT).</summary>
public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    int? UserId { get; }
    int? CustomerId { get; }
    bool IsAdmin { get; }
}
