using SolutionOrdersMobile.Domain.Entities;

namespace SolutionOrdersMobile.Domain.Interfaces.Repositories;

public interface IReviewRepository : IRepository<Review>
{
    Task<IEnumerable<Review>> GetByProductAsync(int productId);
    Task<bool> ExistsAsync(int customerId, int productId, CancellationToken cancellationToken = default);
}
