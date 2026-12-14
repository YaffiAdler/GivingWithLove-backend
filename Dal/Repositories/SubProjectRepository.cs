using Dal.Abstractions;
using Dal.Models;
using Microsoft.EntityFrameworkCore;

namespace Dal.Repositories
{
    public class SubProjectRepository : ISubProjectRepository, IActivatableRepository
    {
        private readonly DbManager db;

        public SubProjectRepository(DbManager db)
        {
            this.db = db;
        }

        public async Task<List<SubProject>> GetAllAsync(bool activeOnly, CancellationToken ct)
        {
            IQueryable<SubProject> subProjects = db.SubProjects.AsNoTracking();
            if (activeOnly)
                subProjects = subProjects.Where(subProject => subProject.IsActive);
            return await subProjects.ToListAsync(ct);
        }

        public async Task<SubProject?> GetByIdAsync(int id, CancellationToken ct)
        {
            return await db.SubProjects.AsNoTracking().FirstOrDefaultAsync(subProject => subProject.SubProjectCode == id, ct);
        }

        public async Task<SubProject> CreateAsync(SubProject item, CancellationToken ct)
        {
            await ActiveReferences.ProjectAsync(db, item.ProjectCode, null, ct);
            db.SubProjects.Add(item);
            await db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<bool> UpdateAsync(SubProject item, CancellationToken ct)
        {
            SubProject? existing = await db.SubProjects.FirstOrDefaultAsync(subProject => subProject.SubProjectCode == item.SubProjectCode, ct);
            if (existing == null)
                return false;

            await ActiveReferences.ProjectAsync(db, item.ProjectCode, existing.ProjectCode, ct);
            bool isActive = existing.IsActive;
            db.Entry(existing).CurrentValues.SetValues(item);
            existing.IsActive = isActive; // an update never changes the active state
            await db.SaveChangesAsync(ct);
            return true;
        }

                // Removed only when no volunteering and no task refers to it; otherwise it stays for the history and is deactivated.
        public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken ct)
        {
            SubProject? existing = await db.SubProjects.FirstOrDefaultAsync(subProject => subProject.SubProjectCode == id, ct);
            if (existing == null)
                return DeleteOutcome.NotFound;

            bool inUse = await db.Volunteerings.AnyAsync(volunteering => volunteering.SubProjectCode == id, ct)
                || await db.VolunteeringTasks.AnyAsync(task => task.SubProjectCode == id, ct);
            if (inUse)
            {
                existing.IsActive = false;
                await db.SaveChangesAsync(ct);
                return DeleteOutcome.Deactivated;
            }

            db.SubProjects.Remove(existing);
            await db.SaveChangesAsync(ct);
            return DeleteOutcome.Deleted;
        }

        public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct)
        {
            SubProject? existing = await db.SubProjects.FirstOrDefaultAsync(subProject => subProject.SubProjectCode == id, ct);
            if (existing == null)
                return false;

            existing.IsActive = isActive;
            await db.SaveChangesAsync(ct);
            return true;
        }
    }
}
