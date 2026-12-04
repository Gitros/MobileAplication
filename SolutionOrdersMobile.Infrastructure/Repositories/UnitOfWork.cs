using Microsoft.EntityFrameworkCore;
using Npgsql;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;
using SolutionOrdersMobile.Infrastructure.Persistence;

namespace SolutionOrdersMobile.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IBrandRepository Brands { get; }
    public ICategoryRepository Categories { get; }
    public IProductRepository Products { get; }
    public ITagRepository Tags { get; }
    public ICustomerRepository Customers { get; }
    public IAddressRepository Addresses { get; }
    public IOrderRepository Orders { get; }
    public IReviewRepository Reviews { get; }
    public IUserRepository Users { get; }

    public UnitOfWork(
        AppDbContext context,
        IBrandRepository brands,
        ICategoryRepository categories,
        IProductRepository products,
        ITagRepository tags,
        ICustomerRepository customers,
        IAddressRepository addresses,
        IOrderRepository orders,
        IReviewRepository reviews,
        IUserRepository users)
    {
        _context = context;
        Brands = brands;
        Categories = categories;
        Products = products;
        Tags = tags;
        Customers = customers;
        Addresses = addresses;
        Orders = orders;
        Reviews = reviews;
        Users = users;
    }

    /// <summary>
    /// Zapisuje wszystkie zmiany w jednej transakcji. Konflikty współbieżności (xmin) i naruszenie
    /// ograniczenia stanu magazynowego zamienia na <see cref="ConcurrencyConflictException"/>.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "The data was modified by another request (e.g. product stock changed). Please refresh and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.CheckViolation } pg
                                           && pg.ConstraintName == "CK_Products_StockQuantity_NonNegative")
        {
            throw new ConcurrencyConflictException(
                "Product stock changed in the meantime and is no longer sufficient. Please refresh and try again.", ex);
        }
    }

    public void Dispose() => _context.Dispose();
}
