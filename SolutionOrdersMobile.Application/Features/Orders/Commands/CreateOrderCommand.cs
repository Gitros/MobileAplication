using FluentValidation;
using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Orders.Commands;

public record CreateOrderItemRequest(int ProductId, int Quantity);

/// <summary>Zamówienie składa zalogowany klient; identyfikator klienta pochodzi z tokena, nie z treści żądania.</summary>
public record CreateOrderCommand(string? Notes, int ShippingAddressId, List<CreateOrderItemRequest> Items) : IRequest<int>;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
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
    private readonly ICurrentUserService _currentUser;

    public CreateOrderCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var customerId = _currentUser.GetRequiredCustomerId();

        var address = await _uow.Addresses.GetByIdAsync(request.ShippingAddressId)
            ?? throw new NotFoundException(nameof(Address), request.ShippingAddressId);

        // Ten sam produkt podany kilka razy traktujemy jak jedną pozycję.
        var requestedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .ToList();

        // Wszystkie produkty jednym zapytaniem.
        var products = (await _uow.Products.GetByIdsAsync(requestedItems.Select(i => i.ProductId), cancellationToken))
            .ToDictionary(p => p.Id);

        var lines = requestedItems.Select(item =>
            products.TryGetValue(item.ProductId, out var product)
                ? (product, item.Quantity)
                : throw new NotFoundException(nameof(Product), item.ProductId));

        // Reguły (adres klienta, aktywność, stan) pilnuje encja Order. Zmniejszony stan i nowe zamówienie
        // zapisują się w jednym SaveChanges, czyli w jednej transakcji, a xmin chroni przed wyścigiem.
        var order = Order.Create(customerId, address, lines, request.Notes, DateTime.UtcNow);

        await _uow.Orders.AddAsync(order);
        await _uow.SaveChangesAsync(cancellationToken);
        return order.Id;
    }
}
