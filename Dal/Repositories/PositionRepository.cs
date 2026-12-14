using Dal.Abstractions;
using Dal.Models;
using Microsoft.EntityFrameworkCore;

namespace Dal.Repositories
{
    public class PositionRepository : IPositionRepository, IActivatableRepository
    {
        private readonly DbManager db;

        public PositionRepository(DbManager db)
        {
            this.db = db;
        }

        public async Task<List<Position>> GetAllAsync(bool activeOnly, CancellationToken ct)
        {
            IQueryable<Position> positions = db.Positions.AsNoTracking();
            if (activeOnly)
                positions = positions.Where(position => position.IsActive);
            return await positions.ToListAsync(ct);
        }

        public async Task<Position?> GetByIdAsync(int id, CancellationToken ct)
        {
            return await db.Positions.AsNoTracking().FirstOrDefaultAsync(position => position.PositionCode == id, ct);
        }

        public async Task<Position> CreateAsync(Position item, CancellationToken ct)
        {
            db.Positions.Add(item);
            await db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<bool> UpdateAsync(Position item, CancellationToken ct)
        {
            Position? existing = await db.Positions.FirstOrDefaultAsync(position => position.PositionCode == item.PositionCode, ct);
            if (existing == null)
                return false;

            bool isActive = existing.IsActive;
            db.Entry(existing).CurrentValues.SetValues(item);
            existing.IsActive = isActive; // an update never changes the active state
            await db.SaveChangesAsync(ct);
            return true;
        }

                // Removed only when no volunteer holds the position; otherwise it stays for the history and is deactivated.
        public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken ct)
        {
            Position? existing = await db.Positions.FirstOrDefaultAsync(position => position.PositionCode == id, ct);
            if (existing == null)
                return DeleteOutcome.NotFound;

            if (await db.Volunteers.AnyAsync(volunteer => volunteer.PositionCode == id, ct))
            {
                existing.IsActive = false;
                await db.SaveChangesAsync(ct);
                return DeleteOutcome.Deactivated;
            }

            db.Positions.Remove(existing);
            await db.SaveChangesAsync(ct);
            return DeleteOutcome.Deleted;
        }

        public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct)
        {
            Position? existing = await db.Positions.FirstOrDefaultAsync(position => position.PositionCode == id, ct);
            if (existing == null)
                return false;

            existing.IsActive = isActive;
            await db.SaveChangesAsync(ct);
            return true;
        }
    }
}
