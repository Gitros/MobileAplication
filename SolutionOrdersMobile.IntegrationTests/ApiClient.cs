using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolutionOrdersMobile.IntegrationTests;

public record AuthUser(int Id, string Email, string Role, int? CustomerId, string? FullName);
public record AuthResponse(string Token, DateTime ExpiresAt, AuthUser User);
public record ApiError(string Message);
public record IdResponse(int Id);
public record ProductResponse(int Id, string Name, int StockQuantity, bool IsActive);
public record OrderResponse(int Id, string Status, decimal TotalAmount, int CustomerId, List<string> AllowedStatusTransitions);

/// <summary>Pomocnicze wywołania API używane w testach.</summary>
public static class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static HttpClient WithToken(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<T> ReadAs<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static async Task<HttpClient> AsAdmin(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        response.EnsureSuccessStatusCode();
        return client.WithToken((await response.ReadAs<AuthResponse>()).Token);
    }

    /// <summary>Rejestruje nowego klienta (unikalny e-mail) z jednym adresem dostawy.</summary>
    public static async Task<(HttpClient Client, AuthUser User, int AddressId)> AsNewCustomer(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = $"customer-{Guid.NewGuid():N}@tests.local";
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { firstName = "Test", lastName = "Customer", email, password = "Password123" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.ReadAs<AuthResponse>();
        client.WithToken(auth.Token);

        var address = await client.PostAsJsonAsync("/api/addresses", new
        {
            street = "Testowa 1", city = "Warszawa", postalCode = "00-001", country = "PL",
            isDefault = true, customerId = auth.User.CustomerId
        });
        Assert.Equal(HttpStatusCode.Created, address.StatusCode);

        return (client, auth.User, (await address.ReadAs<IdResponse>()).Id);
    }

    /// <summary>Tworzy (jako admin) nowy produkt o zadanym stanie, żeby testy nie wpływały na siebie nawzajem.</summary>
    public static async Task<int> CreateProduct(this HttpClient admin, int stock, decimal price = 10m)
    {
        var response = await admin.PostAsJsonAsync("/api/products", new
        {
            name = $"Test product {Guid.NewGuid():N}"[..30],
            description = "Integration test product",
            price,
            stockQuantity = stock,
            weightGrams = 100,
            imageUrl = (string?)null,
            brandId = 1,
            categoryId = 1,
            tagIds = Array.Empty<int>()
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadAs<IdResponse>()).Id;
    }

    public static async Task<int> GetStock(this HttpClient client, int productId) =>
        (await (await client.GetAsync($"/api/products/{productId}")).ReadAs<ProductResponse>()).StockQuantity;

    public static Task<HttpResponseMessage> PlaceOrder(this HttpClient customer, int addressId, int productId, int quantity) =>
        customer.PostAsJsonAsync("/api/orders", new
        {
            shippingAddressId = addressId,
            items = new[] { new { productId, quantity } }
        });
}
