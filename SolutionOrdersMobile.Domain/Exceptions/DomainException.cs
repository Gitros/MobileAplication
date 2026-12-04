namespace SolutionOrdersMobile.Domain.Exceptions;

/// <summary>
/// Naruszenie reguły biznesowej wynikające z danych wejściowych (API zwraca 400).
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

/// <summary>
/// Operacja jest niedozwolona w bieżącym stanie obiektu (API zwraca 409).
/// </summary>
public class DomainConflictException : DomainException
{
    public DomainConflictException(string message) : base(message) { }
}
