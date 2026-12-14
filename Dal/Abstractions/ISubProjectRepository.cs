using Dal.Models;

namespace Dal.Abstractions
{
    public interface ISubProjectRepository : IWriteRepository<SubProject>, IActivatableRepository
    {
        Task<List<SubProject>> GetAllAsync(bool activeOnly, CancellationToken ct);

        Task<SubProject?> GetByIdAsync(int id, CancellationToken ct);
    }
}
