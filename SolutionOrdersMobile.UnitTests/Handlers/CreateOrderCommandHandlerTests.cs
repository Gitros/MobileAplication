using NSubstitute;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Features.Orders.Commands;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Handlers;

public class CreateOrderCommandHandlerTests : HandlerTestBase
{
    private const int CustomerId = 7;
    private readonly CreateOrderCommandHandler _handler;

    public CreateOrderCommandHandlerTests()
    {
        _handler = new CreateOrderCommandHandler(Uow, CurrentUser);
        LoggedInAsCustomer(CustomerId);
        Addresses.GetByIdAsync(10).Returns(TestData.Address(id: 10, customerId: CustomerId));
        Addresses.GetByIdAsync(20).Returns(TestData.Address(id: 20, customerId: 99));
    }

    private void ProductsInDb(params Product[] products) =>
        Products.GetByIdsAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => products.Where(p => call.Arg<IEnumerable<int>>().Contains(p.Id)).ToList());

    [Fact]
    public async Task DecreasesStock_AndSavesOrderInOneUnitOfWork()
    {
        var whey = TestData.Product(id: 1, price: 100m, stock: 10);
        var bar = TestData.Product(id: 2, price: 5m, stock: 50);
        ProductsInDb(whey, bar);

        await _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 2), new(2, 10)]), CancellationToken.None);

        Assert.Equal(8, whey.StockQuantity);
        Assert.Equal(40, bar.StockQuantity);
        await Orders.Received(1).AddAsync(Arg.Is<Order>(o => o.CustomerId == CustomerId && o.TotalAmount == 250m));
        await Uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoadsAllProductsWithASingleQuery()
    {
        ProductsInDb(TestData.Product(id: 1), TestData.Product(id: 2), TestData.Product(id: 3));

        await _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 1), new(2, 1), new(3, 1)]), CancellationToken.None);

        await Products.Received(1).GetByIdsAsync(
            Arg.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 1, 2, 3 })),
            Arg.Any<CancellationToken>());
        await Products.DidNotReceive().GetByIdAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task MergesRepeatedProductIntoOneLine()
    {
        var product = TestData.Product(id: 1, stock: 10);
        ProductsInDb(product);

        await _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 2), new(1, 3)]), CancellationToken.None);

        Assert.Equal(5, product.StockQuantity);
        await Orders.Received(1).AddAsync(Arg.Is<Order>(o => o.OrderItems.Count == 1 && o.OrderItems.Single().Quantity == 5));
    }

    [Fact]
    public async Task InsufficientStock_Throws_AndNothingIsSaved()
    {
        ProductsInDb(TestData.Product(id: 1, stock: 1));

        await Assert.ThrowsAsync<InsufficientStockException>(() =>
            _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 2)]), CancellationToken.None));

        await Orders.DidNotReceive().AddAsync(Arg.Any<Order>());
        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddressOfAnotherCustomer_Throws_AndNothingIsSaved()
    {
        var product = TestData.Product(id: 1, stock: 10);
        ProductsInDb(product);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new CreateOrderCommand(null, 20, [new(1, 1)]), CancellationToken.None));

        Assert.Contains("does not belong", ex.Message);
        Assert.Equal(10, product.StockQuantity);
        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownProduct_ThrowsNotFound()
    {
        ProductsInDb(TestData.Product(id: 1));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 1), new(404, 1)]), CancellationToken.None));

        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownAddress_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(new CreateOrderCommand(null, 12345, [new(1, 1)]), CancellationToken.None));
    }

    [Fact]
    public async Task AdminAccount_CannotPlaceOrders()
    {
        LoggedInAsAdmin();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            _handler.Handle(new CreateOrderCommand(null, 10, [new(1, 1)]), CancellationToken.None));
    }
}
