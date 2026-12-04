namespace SolutionOrdersMobile.Application.Common.Exceptions;

/// <summary>Użytkownik jest zalogowany, ale nie ma dostępu do zasobu (API zwraca 403).</summary>
public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message = "You do not have access to this resource.") : base(message) { }
}
