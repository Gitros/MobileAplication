using AutoMapper;
using MediatR;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Application.Features.Orders.DTOs;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Orders.Queries;

/// <summary>Administrator dostaje wszystkie zamówienia, klient tylko swoje.</summary>
public record GetAllOrdersQuery : IRequest<IEnumerable<OrderDto>>;

public class GetAllOrdersQueryHandler : IRequestHandler<GetAllOrdersQuery, IEnumerable<OrderDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public GetAllOrdersQueryHandler(IUnitOfWork uow, IMapper mapper, ICurrentUserService currentUser)
    {
        _uow = uow;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<IEnumerable<OrderDto>> Handle(GetAllOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = _currentUser.IsAdmin
            ? await _uow.Orders.GetAllAsync()
            : await _uow.Orders.GetByCustomerAsync(_currentUser.GetRequiredCustomerId());
        return _mapper.Map<IEnumerable<OrderDto>>(orders.OrderByDescending(o => o.CreatedAt));
    }
}
