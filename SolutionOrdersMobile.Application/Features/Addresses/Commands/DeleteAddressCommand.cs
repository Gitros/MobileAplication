using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Addresses.Commands;

public record DeleteAddressCommand(int Id) : IRequest;

public class DeleteAddressCommandHandler : IRequestHandler<DeleteAddressCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    public DeleteAddressCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser) { _uow = uow; _currentUser = currentUser; }

    public async Task Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        var address = await _uow.Addresses.GetByIdAsync(request.Id)
            ?? throw new NotFoundException(nameof(Address), request.Id);
        _currentUser.EnsureCanAccessCustomer(address.CustomerId);
        _uow.Addresses.Remove(address);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
