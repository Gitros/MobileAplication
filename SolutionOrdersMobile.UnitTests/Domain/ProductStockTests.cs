using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Domain;

public class ProductStockTests
{
    [Fact]
    public void DecreaseStock_AllowsTakingTheLastItem()
    {
        var product = TestData.Product(stock: 2);

        product.DecreaseStock(2);

        Assert.Equal(0, product.StockQuantity);
    }

    [Fact]
    public void DecreaseStock_Throws_WhenNotEnoughStock()
    {
        var product = TestData.Product(stock: 2);

        Assert.Throws<InsufficientStockException>(() => product.DecreaseStock(3));
        Assert.Equal(2, product.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StockChanges_RequirePositiveQuantity(int quantity)
    {
        var product = TestData.Product();

        Assert.Throws<DomainException>(() => product.DecreaseStock(quantity));
        Assert.Throws<DomainException>(() => product.IncreaseStock(quantity));
    }

    [Fact]
    public void IncreaseStock_AddsItemsBack()
    {
        var product = TestData.Product(stock: 1);

        product.IncreaseStock(4);

        Assert.Equal(5, product.StockQuantity);
    }
}
