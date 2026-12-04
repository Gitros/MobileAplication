using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.UnitTests;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    public static Product Product(int id = 1, decimal price = 50m, int stock = 10, bool active = true) => new()
    {
        Id = id,
        Name = $"Product {id}",
        Price = price,
        StockQuantity = stock,
        IsActive = active,
    };

    public static Address Address(int id = 1, int customerId = 1) => new()
    {
        Id = id,
        CustomerId = customerId,
        Street = "Prosta 1",
        City = "Łódź",
        PostalCode = "90-001",
        Country = "PL",
    };

    /// <summary>Zamówienie w statusie Pending z jedną pozycją.</summary>
    public static Order PendingOrder(Product? product = null, int quantity = 2, int customerId = 1) =>
        Order.Create(customerId, Address(customerId: customerId), [(product ?? Product(), quantity)], null, Now);
}
