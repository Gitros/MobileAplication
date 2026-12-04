namespace SolutionOrdersMobile.Domain.Exceptions;

public class InsufficientStockException : DomainConflictException
{
    public int ProductId { get; }
    public int Requested { get; }
    public int Available { get; }

    public InsufficientStockException(int productId, string productName, int requested, int available)
        : base($"Insufficient stock for product \"{productName}\" ({productId}): requested {requested}, available {available}.")
    {
        ProductId = productId;
        Requested = requested;
        Available = available;
    }
}
