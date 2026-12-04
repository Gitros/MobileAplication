using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Domain;

public class OrderStatusTransitionTests
{
    [Fact]
    public void HappyPath_PendingPaidShippedDelivered()
    {
        var order = TestData.PendingOrder();

        order.MarkAsPaid();
        Assert.Equal(OrderStatus.Paid, order.Status);
        order.Ship();
        Assert.Equal(OrderStatus.Shipped, order.Status);
        order.Deliver();
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Empty(order.GetAllowedTransitions());
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Paid)]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Paid, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Paid, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    public void ChangeStatus_AllowsValidTransition(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);

        order.ChangeStatus(to);

        Assert.Equal(to, order.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Pending, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Pending, OrderStatus.Pending)]
    [InlineData(OrderStatus.Paid, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Paid, OrderStatus.Pending)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Paid)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Paid)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Pending)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Cancelled)]
    public void ChangeStatus_RejectsInvalidTransition(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);

        var ex = Assert.Throws<InvalidOrderStatusTransitionException>(() => order.ChangeStatus(to));

        Assert.Equal(from, ex.From);
        Assert.Equal(to, ex.To);
        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void Cancel_ReturnsReservedStock()
    {
        var product = TestData.Product(stock: 10);
        var order = TestData.PendingOrder(product, quantity: 4);
        Assert.Equal(6, product.StockQuantity);

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(10, product.StockQuantity);
    }

    [Fact]
    public void Cancel_AfterShipping_IsRejected_AndStockStaysReserved()
    {
        var product = TestData.Product(stock: 10);
        var order = TestData.PendingOrder(product, quantity: 4);
        order.MarkAsPaid();
        order.Ship();

        Assert.Throws<InvalidOrderStatusTransitionException>(() => order.Cancel());
        Assert.Equal(6, product.StockQuantity);
    }

    [Fact]
    public void InvalidTransitionMessage_ListsAllowedStatuses()
    {
        var order = TestData.PendingOrder();

        var ex = Assert.Throws<InvalidOrderStatusTransitionException>(() => order.Ship());

        Assert.Equal("Cannot change order status from Pending to Shipped. Allowed next statuses: Paid, Cancelled.", ex.Message);
    }

    [Fact]
    public void EnsureCanBeDeleted_OnlyForCancelledOrders()
    {
        var order = TestData.PendingOrder();
        Assert.Throws<DomainConflictException>(() => order.EnsureCanBeDeleted());

        order.Cancel();
        order.EnsureCanBeDeleted();
    }

    private static Order OrderIn(OrderStatus status)
    {
        var order = TestData.PendingOrder();
        switch (status)
        {
            case OrderStatus.Paid:
                order.MarkAsPaid();
                break;
            case OrderStatus.Shipped:
                order.MarkAsPaid();
                order.Ship();
                break;
            case OrderStatus.Delivered:
                order.MarkAsPaid();
                order.Ship();
                order.Deliver();
                break;
            case OrderStatus.Cancelled:
                order.Cancel();
                break;
        }
        Assert.Equal(status, order.Status);
        return order;
    }
}
