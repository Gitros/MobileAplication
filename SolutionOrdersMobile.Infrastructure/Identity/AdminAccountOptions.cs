namespace SolutionOrdersMobile.Infrastructure.Identity;

/// <summary>Dane konta administratora tworzonego przy seedzie (user-secrets albo zmienne AdminAccount__*).</summary>
public class AdminAccountOptions
{
    public const string SectionName = "AdminAccount";

    public string? Email { get; set; }
    public string? Password { get; set; }
}
