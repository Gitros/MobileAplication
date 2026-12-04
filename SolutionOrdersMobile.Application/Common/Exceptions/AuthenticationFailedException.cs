namespace SolutionOrdersMobile.Application.Common.Exceptions;

/// <summary>Błędne dane logowania (API zwraca 401).</summary>
public class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message = "Invalid email or password.") : base(message) { }
}
