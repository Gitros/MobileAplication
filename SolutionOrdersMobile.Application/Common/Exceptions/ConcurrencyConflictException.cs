namespace SolutionOrdersMobile.Application.Common.Exceptions;

/// <summary>
/// Dane zmieniły się w bazie między odczytem a zapisem (np. dwa równoczesne zamówienia na ten sam produkt).
/// </summary>
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}
