using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int? WeightGrams { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    /// <summary>Token współbieżności (kolumna systemowa xmin w PostgreSQL).</summary>
    public uint Version { get; set; }

    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    /// <summary>Rezerwuje towar dla zamówienia.</summary>
    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");
        if (!IsActive)
            throw new ProductUnavailableException(Id, Name);
        if (StockQuantity < quantity)
            throw new InsufficientStockException(Id, Name, quantity, StockQuantity);

        StockQuantity -= quantity;
    }

    /// <summary>Zwraca towar na stan, np. po anulowaniu zamówienia.</summary>
    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");

        StockQuantity += quantity;
    }
}
