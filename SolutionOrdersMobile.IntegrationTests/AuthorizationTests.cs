using System.Net;
using System.Net.Http.Json;

namespace SolutionOrdersMobile.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory factory)
{
    [Fact]
    public async Task Catalog_IsPublic_ButOrdersRequireLogin()
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/categories", new { name = "X" })).StatusCode);
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsCustomerToken()
    {
        var client = factory.CreateClient();
        var email = $"login-{Guid.NewGuid():N}@tests.local";
        await client.PostAsJsonAsync("/api/auth/register", new { firstName = "Ola", lastName = "Test", email, password = "Password123" });

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Password123" });
        var auth = await login.ReadAs<AuthResponse>();

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("Customer", auth.User.Role);
        Assert.NotNull(auth.User.CustomerId);

        var me = await client.WithToken(auth.Token).GetAsync("/api/auth/me");
        Assert.Equal(email, (await me.ReadAs<AuthUser>()).Email);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Invalid email or password.", (await response.ReadAs<ApiError>()).Message);
    }

    [Fact]
    public async Task OnlyAdmin_CanManageCatalog()
    {
        var (customer, _, _) = await factory.AsNewCustomer();
        var admin = await factory.AsAdmin();

        Assert.Equal(HttpStatusCode.Forbidden, (await customer.PostAsJsonAsync("/api/brands", new { name = "Nope" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/brands", new { name = $"Brand {Guid.NewGuid():N}"[..20] })).StatusCode);
    }

    [Fact]
    public async Task Customer_SeesOnlyOwnOrders()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 10);
        var (alice, _, aliceAddress) = await factory.AsNewCustomer();
        var (bob, _, _) = await factory.AsNewCustomer();

        var created = await alice.PlaceOrder(aliceAddress, productId, 1);
        var orderId = (await created.ReadAs<IdResponse>()).Id;

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);
        Assert.DoesNotContain((await (await bob.GetAsync("/api/orders")).ReadAs<List<OrderResponse>>()), o => o.Id == orderId);
        Assert.Contains((await (await alice.GetAsync("/api/orders")).ReadAs<List<OrderResponse>>()), o => o.Id == orderId);
    }

    [Fact]
    public async Task Customer_CannotChangeOrderStatus()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 5);
        var (customer, _, addressId) = await factory.AsNewCustomer();
        var orderId = (await (await customer.PlaceOrder(addressId, productId, 1)).ReadAs<IdResponse>()).Id;

        var response = await customer.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Paid" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
