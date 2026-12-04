using FluentValidation;
using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Orders.Commands;

public record CreateOrderItemRequest(int ProductId, int Quantity);
public record CreateOrderCommand(string? Notes, int CustomerId, int ShippingAddressId, List<CreateOrderItemRequest> Items) : IRequest<int>;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0);
        RuleFor(x => x.ShippingAddressId).GreaterThan(0);
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes != null);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0);
            item.RuleFor(i => i.Quantity).GreaterThan(0);
        });
    }
}

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, int>
{
    private readonly IUnitOfWork _uow;
    public CreateOrderCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<int> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var address = await _uow.Addresses.GetByIdAsync(request.ShippingAddressId)
            ?? throw new NotFoundException(nameof(Address), request.ShippingAddressId);
        if (address.CustomerId != request.CustomerId)
            throw new DomainException("Shipping address does not belong to the customer.");

        // Ten sam produkt podany kilka razy traktujemy jak jedną pozycję.
        var requestedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(i => i.Quantity) })
            .ToList();

        // Wszystkie produkty jednym zapytaniem.
        var products = (await _uow.Products.GetByIdsAsync(requestedItems.Select(i => i.ProductId), cancellationToken))
            .ToDictionary(p => p.Id);

        var orderItems = new List<OrderItem>();
        foreach (var item in requestedItems)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new NotFoundException(nameof(Product), item.ProductId);

            // Sprawdza aktywność i dostępność, a potem zmniejsza stan.
            // Zmiana stanu i zamówienie zapisują się w jednym SaveChanges, czyli w jednej transakcji.
            product.DecreaseStock(item.Quantity);
            orderItems.Add(new OrderItem { ProductId = product.Id, Quantity = item.Quantity, UnitPrice = product.Price });
        }

        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
            Status = OrderStatus.Pending,
            TotalAmount = orderItems.Sum(i => i.UnitPrice * i.Quantity),
            Notes = request.Notes,
            CustomerId = request.CustomerId,
            ShippingAddressId = request.ShippingAddressId,
            CreatedAt = DateTime.UtcNow,
            OrderItems = orderItems
        };

        await _uow.Orders.AddAsync(order);
        await _uow.SaveChangesAsync(cancellationToken);
        return order.Id;
    }
}
