using FluentValidation;
using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Exceptions;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Reviews.Commands;

/// <summary>Opinię dodaje zalogowany klient; autor pochodzi z tokena.</summary>
public record CreateReviewCommand(int Rating, string? Comment, int ProductId) : IRequest<int>;

public class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(1000).When(x => x.Comment != null);
        RuleFor(x => x.ProductId).GreaterThan(0);
    }
}

public class CreateReviewCommandHandler : IRequestHandler<CreateReviewCommand, int>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CreateReviewCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<int> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
    {
        var customerId = _currentUser.GetRequiredCustomerId();

        _ = await _uow.Products.GetByIdAsync(request.ProductId)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        if (await _uow.Reviews.ExistsAsync(customerId, request.ProductId, cancellationToken))
            throw new DomainConflictException("You have already reviewed this product. Edit your existing review instead.");

        var review = new Review
        {
            Rating = request.Rating,
            Comment = request.Comment,
            CustomerId = customerId,
            ProductId = request.ProductId,
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Reviews.AddAsync(review);
        await _uow.SaveChangesAsync(cancellationToken);
        return review.Id;
    }
}
