using NSubstitute;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.UnitTests.Handlers;

public abstract class HandlerTestBase
{
    protected readonly IUnitOfWork Uow = Substitute.For<IUnitOfWork>();
    protected readonly IProductRepository Products = Substitute.For<IProductRepository>();
    protected readonly IAddressRepository Addresses = Substitute.For<IAddressRepository>();
    protected readonly IOrderRepository Orders = Substitute.For<IOrderRepository>();
    protected readonly IUserRepository Users = Substitute.For<IUserRepository>();
    protected readonly ICurrentUserService CurrentUser = Substitute.For<ICurrentUserService>();

    protected HandlerTestBase()
    {
        Uow.Products.Returns(Products);
        Uow.Addresses.Returns(Addresses);
        Uow.Orders.Returns(Orders);
        Uow.Users.Returns(Users);
    }

    protected void LoggedInAsCustomer(int customerId)
    {
        CurrentUser.IsAuthenticated.Returns(true);
        CurrentUser.IsAdmin.Returns(false);
        CurrentUser.CustomerId.Returns(customerId);
    }

    protected void LoggedInAsAdmin()
    {
        CurrentUser.IsAuthenticated.Returns(true);
        CurrentUser.IsAdmin.Returns(true);
        CurrentUser.CustomerId.Returns((int?)null);
    }
}
