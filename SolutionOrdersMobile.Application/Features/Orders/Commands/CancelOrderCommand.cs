using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Orders.Commands;

/// <summary>Anulowanie przed wysyłką: może je zrobić właściciel zamówienia albo administrator.</summary>
public record CancelOrderCommand(int Id) : IRequest;

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CancelOrderCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _uow.Orders.GetWithItemsAsync(request.Id)
            ?? throw new NotFoundException(nameof(Order), request.Id);
        _currentUser.EnsureCanAccessCustomer(order.CustomerId);

        order.Cancel(); // zwraca towar na stan
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
