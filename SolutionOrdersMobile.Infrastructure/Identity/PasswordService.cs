using Microsoft.AspNetCore.Identity;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.Infrastructure.Identity;

/// <summary>Hashowanie haseł przez PasswordHasher z ASP.NET Core Identity (PBKDF2 z solą).</summary>
public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
