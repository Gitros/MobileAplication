using AutoMapper;
using MediatR;
using SolutionOrdersMobile.Application.Features.Addresses.DTOs;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Common.Security;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Addresses.Queries;

public record GetAddressesByCustomerQuery(int CustomerId) : IRequest<IEnumerable<AddressDto>>;

public class GetAddressesByCustomerQueryHandler : IRequestHandler<GetAddressesByCustomerQuery, IEnumerable<AddressDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;
    public GetAddressesByCustomerQueryHandler(IUnitOfWork uow, IMapper mapper, ICurrentUserService currentUser) { _uow = uow; _mapper = mapper; _currentUser = currentUser; }

    public async Task<IEnumerable<AddressDto>> Handle(GetAddressesByCustomerQuery request, CancellationToken cancellationToken)
    {
        _currentUser.EnsureCanAccessCustomer(request.CustomerId);
        var addresses = await _uow.Addresses.GetByCustomerAsync(request.CustomerId);
        return _mapper.Map<IEnumerable<AddressDto>>(addresses);
    }
}
