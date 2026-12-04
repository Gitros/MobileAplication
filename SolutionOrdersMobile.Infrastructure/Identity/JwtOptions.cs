using System.ComponentModel.DataAnnotations;

namespace SolutionOrdersMobile.Infrastructure.Identity;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Klucz HMAC-SHA256, co najmniej 32 znaki. Ustawiany przez user-secrets albo zmienną Jwt__Key.</summary>
    [Required(ErrorMessage = "Jwt:Key is not configured. Set it with 'dotnet user-secrets set \"Jwt:Key\" \"<at least 32 characters>\"' or the Jwt__Key environment variable.")]
    [MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters long.")]
    public string Key { get; set; } = string.Empty;

    [Required] public string Issuer { get; set; } = "SupplementStore";
    [Required] public string Audience { get; set; } = "SupplementStoreMobile";
    [Range(1, 60 * 24 * 30)] public int ExpiresMinutes { get; set; } = 120;
}
