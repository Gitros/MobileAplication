using SolutionOrdersMobile.Domain.Enums;

namespace SolutionOrdersMobile.Domain.Entities;

/// <summary>
/// Konto logowania. Klient ma powiązany profil <see cref="Entities.Customer"/>, administrator nie.
/// </summary>
public class User
{
    public int Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public int? CustomerId { get; private set; }
    public Customer? Customer { get; private set; }

    private User() { } // EF Core

    public static User CreateCustomer(string email, Customer customer, DateTime now) => new()
    {
        Email = NormalizeEmail(email),
        Role = UserRole.Customer,
        Customer = customer,
        CreatedAt = now,
    };

    public static User CreateAdmin(string email, DateTime now) => new()
    {
        Email = NormalizeEmail(email),
        Role = UserRole.Admin,
        CreatedAt = now,
    };

    /// <summary>Hash liczy warstwa infrastruktury; encja nigdy nie widzi hasła jawnym tekstem dłużej niż to konieczne.</summary>
    public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
