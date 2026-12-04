using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Reviews.Commands;

public record DeleteReviewCommand(int Id) : IRequest;

public class DeleteReviewCommandHandler : IRequestHandler<DeleteReviewCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    public DeleteReviewCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser) { _uow = uow; _currentUser = currentUser; }

    public async Task Handle(DeleteReviewCommand request, CancellationToken cancellationToken)
    {
        var review = await _uow.Reviews.GetByIdAsync(request.Id)
            ?? throw new NotFoundException(nameof(Review), request.Id);
        _currentUser.EnsureCanAccessCustomer(review.CustomerId);
        _uow.Reviews.Remove(review);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
