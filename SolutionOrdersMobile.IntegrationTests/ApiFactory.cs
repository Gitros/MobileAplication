using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace SolutionOrdersMobile.IntegrationTests;

/// <summary>
/// Uruchamia API na prawdziwym PostgreSQL w kontenerze. Migracje i seed (z kontem admina)
/// wykonują się przy starcie, dokładnie jak w produkcji.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@tests.local";
    public const string AdminPassword = "AdminTest123";

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _db.GetConnectionString());
        builder.UseSetting("Jwt:Key", "integration-tests-signing-key-0123456789abcdef");
        builder.UseSetting("AdminAccount:Email", AdminEmail);
        builder.UseSetting("AdminAccount:Password", AdminPassword);
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        _ = Server; // wymusza start aplikacji (migracje + seed) przed pierwszym testem
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
