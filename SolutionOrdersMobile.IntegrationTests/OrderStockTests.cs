using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OrderStockTests(ApiFactory factory)
{
    [Fact]
    public async Task PlacingOrder_DecreasesStock_AndCancellingReturnsIt()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 10, price: 25m);
        var (customer, _, addressId) = await factory.AsNewCustomer();

        var created = await customer.PlaceOrder(addressId, productId, 4);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var orderId = (await created.ReadAs<IdResponse>()).Id;
        Assert.Equal(6, await customer.GetStock(productId));

        var order = await (await customer.GetAsync($"/api/orders/{orderId}")).ReadAs<OrderResponse>();
        Assert.Equal("Pending", order.Status);
        Assert.Equal(100m, order.TotalAmount);

        Assert.Equal(HttpStatusCode.NoContent, (await customer.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);
        Assert.Equal(10, await customer.GetStock(productId));
    }

    [Fact]
    public async Task InsufficientStock_Returns409_WithReadableMessage()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 2);
        var (customer, _, addressId) = await factory.AsNewCustomer();

        var response = await customer.PlaceOrder(addressId, productId, 3);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("requested 3, available 2", (await response.ReadAs<ApiError>()).Message);
        Assert.Equal(2, await customer.GetStock(productId));
    }

    [Fact]
    public async Task ShippingAddressOfAnotherCustomer_Returns400()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 5);
        var (alice, _, _) = await factory.AsNewCustomer();
        var (_, _, bobAddress) = await factory.AsNewCustomer();

        var response = await alice.PlaceOrder(bobAddress, productId, 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Shipping address does not belong to the customer.", (await response.ReadAs<ApiError>()).Message);
        Assert.Equal(5, await alice.GetStock(productId));
    }

    [Fact]
    public async Task InvalidStatusTransition_Returns409_AndCancelAfterShippingIsRejected()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 5);
        var (customer, _, addressId) = await factory.AsNewCustomer();
        var orderId = (await (await customer.PlaceOrder(addressId, productId, 1)).ReadAs<IdResponse>()).Id;

        var skip = await admin.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);
        Assert.Contains("Allowed next statuses: Paid, Cancelled", (await skip.ReadAs<ApiError>()).Message);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Paid" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Shipped" })).StatusCode);

        var cancel = await customer.PostAsync($"/api/orders/{orderId}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal(4, await customer.GetStock(productId));
    }

    [Fact]
    public async Task ConcurrentOrdersForTheLastItem_OnlyOneSucceeds()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 1);
        var customers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => factory.AsNewCustomer()));

        var responses = await Task.WhenAll(customers.Select(c => c.Client.PlaceOrder(c.AddressId, productId, 1)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(0, await admin.GetStock(productId));
    }

    [Fact]
    public async Task StaleProductVersion_IsDetectedByXmin_AndTranslatedToConflict()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 10);

        // Dwa niezależne żądania odczytują ten sam stan produktu...
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var uow1 = first.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var uow2 = second.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var p1 = (await uow1.Products.GetByIdsAsync([productId])).Single();
        var p2 = (await uow2.Products.GetByIdsAsync([productId])).Single();

        // ...pierwsze zapisuje zmianę, drugie ma już nieaktualne xmin.
        p1.DecreaseStock(3);
        await uow1.SaveChangesAsync();
        p2.DecreaseStock(5);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => uow2.SaveChangesAsync());
        Assert.Equal(7, await admin.GetStock(productId));
    }

    [Fact]
    public async Task OnlyCancelledOrders_CanBeDeleted()
    {
        var admin = await factory.AsAdmin();
        var productId = await admin.CreateProduct(stock: 5);
        var (customer, _, addressId) = await factory.AsNewCustomer();
        var orderId = (await (await customer.PlaceOrder(addressId, productId, 1)).ReadAs<IdResponse>()).Id;

        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/orders/{orderId}")).StatusCode);

        await customer.PostAsync($"/api/orders/{orderId}/cancel", null);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/orders/{orderId}")).StatusCode);
    }
}
