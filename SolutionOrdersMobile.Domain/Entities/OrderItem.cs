namespace SolutionOrdersMobile.Domain.Entities;

public class OrderItem
{
    public int Id { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    private OrderItem() { } // EF Core

    internal OrderItem(Product product, int quantity)
    {
        Product = product;
        ProductId = product.Id;
        Quantity = quantity;
        UnitPrice = product.Price; // cena z chwili złożenia zamówienia
    }

    public decimal LineTotal => UnitPrice * Quantity;
}
