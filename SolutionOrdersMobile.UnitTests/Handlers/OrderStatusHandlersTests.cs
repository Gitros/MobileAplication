using NSubstitute;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Features.Orders.Commands;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Handlers;

public class OrderStatusHandlersTests : HandlerTestBase
{
    [Fact]
    public async Task CancelOrder_ByOwner_ReturnsStockAndSaves()
    {
        var product = TestData.Product(stock: 10);
        var order = TestData.PendingOrder(product, quantity: 3, customerId: 5);
        Orders.GetWithItemsAsync(1).Returns(order);
        LoggedInAsCustomer(5);

        await new CancelOrderCommandHandler(Uow, CurrentUser).Handle(new CancelOrderCommand(1), CancellationToken.None);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(10, product.StockQuantity);
        await Uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelOrder_ByAnotherCustomer_IsForbidden()
    {
        var product = TestData.Product(stock: 10);
        var order = TestData.PendingOrder(product, quantity: 3, customerId: 5);
        Orders.GetWithItemsAsync(1).Returns(order);
        LoggedInAsCustomer(6);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            new CancelOrderCommandHandler(Uow, CurrentUser).Handle(new CancelOrderCommand(1), CancellationToken.None));

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(7, product.StockQuantity);
        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateStatus_InvalidTransition_ThrowsAndDoesNotSave()
    {
        var order = TestData.PendingOrder();
        Orders.GetWithItemsAsync(1).Returns(order);

        await Assert.ThrowsAsync<InvalidOrderStatusTransitionException>(() =>
            new UpdateOrderStatusCommandHandler(Uow).Handle(new UpdateOrderStatusCommand(1, "Delivered"), CancellationToken.None));

        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateStatus_ToCancelled_ReturnsStock()
    {
        var product = TestData.Product(stock: 10);
        var order = TestData.PendingOrder(product, quantity: 4);
        order.MarkAsPaid();
        Orders.GetWithItemsAsync(1).Returns(order);

        await new UpdateOrderStatusCommandHandler(Uow).Handle(new UpdateOrderStatusCommand(1, "cancelled"), CancellationToken.None);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(10, product.StockQuantity);
    }

    [Fact]
    public async Task DeleteOrder_NotCancelled_IsRejected()
    {
        Orders.GetByIdAsync(1).Returns(TestData.PendingOrder());

        await Assert.ThrowsAsync<DomainConflictException>(() =>
            new DeleteOrderCommandHandler(Uow).Handle(new DeleteOrderCommand(1), CancellationToken.None));

        Orders.DidNotReceive().Remove(Arg.Any<SolutionOrdersMobile.Domain.Entities.Order>());
    }
}
