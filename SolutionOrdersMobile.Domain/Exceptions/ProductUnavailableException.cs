namespace SolutionOrdersMobile.Domain.Exceptions;

public class ProductUnavailableException : DomainConflictException
{
    public int ProductId { get; }

    public ProductUnavailableException(int productId, string productName)
        : base($"Product \"{productName}\" ({productId}) is not available for sale.")
    {
        ProductId = productId;
    }
}
