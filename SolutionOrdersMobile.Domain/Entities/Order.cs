using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.Domain.Entities;

public class Order
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> AllowedTransitions =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Cancelled],
            [OrderStatus.Paid] = [OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Shipped] = [OrderStatus.Delivered],
            [OrderStatus.Delivered] = [],
            [OrderStatus.Cancelled] = [],
        };

    public int Id { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public int CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public int ShippingAddressId { get; private set; }
    public Address ShippingAddress { get; private set; } = null!;
    public ICollection<OrderItem> OrderItems { get; private set; } = new List<OrderItem>();

    private Order() { } // EF Core

    /// <summary>
    /// Tworzy zamówienie i rezerwuje towar. Rzuca wyjątek domenowy, jeśli adres należy do innego klienta,
    /// produkt jest nieaktywny albo brakuje go na stanie.
    /// </summary>
    public static Order Create(
        int customerId,
        Address shippingAddress,
        IEnumerable<(Product Product, int Quantity)> lines,
        string? notes,
        DateTime now)
    {
        if (shippingAddress.CustomerId != customerId)
            throw new DomainException("Shipping address does not belong to the customer.");

        var lineList = lines.ToList();
        if (lineList.Count == 0)
            throw new DomainException("An order must contain at least one item.");
        if (lineList.Select(l => l.Product.Id).Distinct().Count() != lineList.Count)
            throw new DomainException("Each product may appear only once in an order.");

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(now),
            Status = OrderStatus.Pending,
            Notes = notes,
            CustomerId = customerId,
            ShippingAddressId = shippingAddress.Id,
            CreatedAt = now,
        };

        foreach (var (product, quantity) in lineList)
        {
            product.DecreaseStock(quantity);
            order.OrderItems.Add(new OrderItem(product, quantity));
        }

        order.TotalAmount = order.OrderItems.Sum(i => i.LineTotal);
        return order;
    }

    public IReadOnlyCollection<OrderStatus> GetAllowedTransitions() => AllowedTransitions[Status];

    public bool CanTransitionTo(OrderStatus target) => AllowedTransitions[Status].Contains(target);

    public bool CanBeCancelled => CanTransitionTo(OrderStatus.Cancelled);

    public void MarkAsPaid() => TransitionTo(OrderStatus.Paid);

    public void Ship() => TransitionTo(OrderStatus.Shipped);

    public void Deliver() => TransitionTo(OrderStatus.Delivered);

    /// <summary>Anuluje zamówienie przed wysyłką i zwraca towar na stan.</summary>
    public void Cancel()
    {
        TransitionTo(OrderStatus.Cancelled);

        foreach (var item in OrderItems)
        {
            if (item.Product is null)
                throw new InvalidOperationException("Order items must be loaded together with products to cancel an order.");
            item.Product.IncreaseStock(item.Quantity);
        }
    }

    /// <summary>Zmienia status na podany, korzystając z metod domenowych (np. dla PATCH /status).</summary>
    public void ChangeStatus(OrderStatus target)
    {
        switch (target)
        {
            case OrderStatus.Paid: MarkAsPaid(); break;
            case OrderStatus.Shipped: Ship(); break;
            case OrderStatus.Delivered: Deliver(); break;
            case OrderStatus.Cancelled: Cancel(); break;
            default: throw new InvalidOrderStatusTransitionException(Status, target, GetAllowedTransitions());
        }
    }

    /// <summary>Usunąć można tylko anulowane zamówienie, bo jego towar wrócił już na stan.</summary>
    public void EnsureCanBeDeleted()
    {
        if (Status != OrderStatus.Cancelled)
            throw new DomainConflictException("Only cancelled orders can be deleted. Cancel the order first.");
    }

    private void TransitionTo(OrderStatus target)
    {
        if (!CanTransitionTo(target))
            throw new InvalidOrderStatusTransitionException(Status, target, GetAllowedTransitions());
        Status = target;
    }

    private static string GenerateOrderNumber(DateTime now) =>
        $"ORD-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
