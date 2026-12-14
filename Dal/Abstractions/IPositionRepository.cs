using Dal.Models;

namespace Dal.Abstractions
{
    public interface IPositionRepository : IWriteRepository<Position>, IActivatableRepository
    {
        Task<List<Position>> GetAllAsync(bool activeOnly, CancellationToken ct);

        Task<Position?> GetByIdAsync(int id, CancellationToken ct);
    }
}
