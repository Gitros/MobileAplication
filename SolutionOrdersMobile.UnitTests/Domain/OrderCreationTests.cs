using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Domain;

public class OrderCreationTests
{
    [Fact]
    public void Create_ReservesStock_AndCalculatesTotalFromCurrentPrices()
    {
        var whey = TestData.Product(id: 1, price: 100m, stock: 10);
        var creatine = TestData.Product(id: 2, price: 30m, stock: 5);

        var order = Order.Create(1, TestData.Address(customerId: 1), [(whey, 2), (creatine, 3)], "notes", TestData.Now);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(290m, order.TotalAmount);
        Assert.Equal(8, whey.StockQuantity);
        Assert.Equal(2, creatine.StockQuantity);
        Assert.Equal(2, order.OrderItems.Count);
        Assert.StartsWith("ORD-20261204-", order.OrderNumber);
    }

    [Fact]
    public void Create_KeepsPriceFromTheMomentOfOrdering()
    {
        var product = TestData.Product(price: 100m);
        var order = TestData.PendingOrder(product, quantity: 1);

        product.Price = 999m;

        Assert.Equal(100m, order.OrderItems.Single().UnitPrice);
        Assert.Equal(100m, order.TotalAmount);
    }

    [Fact]
    public void Create_Throws_WhenShippingAddressBelongsToAnotherCustomer()
    {
        var product = TestData.Product(stock: 10);
        var foreignAddress = TestData.Address(customerId: 2);

        var ex = Assert.Throws<DomainException>(() =>
            Order.Create(1, foreignAddress, [(product, 1)], null, TestData.Now));

        Assert.Contains("does not belong", ex.Message);
        Assert.Equal(10, product.StockQuantity);
    }

    [Fact]
    public void Create_Throws_WhenStockIsInsufficient()
    {
        var product = TestData.Product(stock: 3);

        var ex = Assert.Throws<InsufficientStockException>(() =>
            Order.Create(1, TestData.Address(), [(product, 4)], null, TestData.Now));

        Assert.Equal(4, ex.Requested);
        Assert.Equal(3, ex.Available);
        Assert.Equal(3, product.StockQuantity);
    }

    [Fact]
    public void Create_Throws_WhenProductIsInactive()
    {
        var product = TestData.Product(active: false);

        Assert.Throws<ProductUnavailableException>(() =>
            Order.Create(1, TestData.Address(), [(product, 1)], null, TestData.Now));
    }

    [Fact]
    public void Create_Throws_WhenThereAreNoItems()
    {
        Assert.Throws<DomainException>(() =>
            Order.Create(1, TestData.Address(), [], null, TestData.Now));
    }

    [Fact]
    public void Create_Throws_WhenTheSameProductAppearsTwice()
    {
        var product = TestData.Product();

        Assert.Throws<DomainException>(() =>
            Order.Create(1, TestData.Address(), [(product, 1), (product, 2)], null, TestData.Now));
    }
}
