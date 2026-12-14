using Dal.Abstractions;
using Dal.Models;
using Dal.Queries;
using Microsoft.EntityFrameworkCore;

namespace Dal.Repositories
{
    public class ProjectRepository : IProjectRepository, IActivatableRepository
    {
        private readonly DbManager db;

        public ProjectRepository(DbManager db)
        {
            this.db = db;
        }

        public async Task<List<Project>> GetAllAsync(bool activeOnly, CancellationToken ct)
        {
            IQueryable<Project> projects = db.Projects.AsNoTracking();
            if (activeOnly)
                projects = projects.Where(project => project.IsActive);
            return await projects.ToListAsync(ct);
        }

        // One SQL query: the departments with their child projects and the sub-projects of each child, joined in SQL.
        // A child is a project whose DomainCode points to the department; a self-parented row is excluded
        // because by ProjectHierarchy.IsDepartment it is a department itself. Projects whose parent is not a department are not reached.
        // Sub-projects attached directly to a department are not part of the tree.
        public async Task<List<DepartmentTreeRow>> GetTreeAsync(CancellationToken ct)
        {
            return await db.Projects
                .AsNoTracking()
                .Where(ProjectHierarchy.IsDepartment)
                .OrderBy(department => department.ProjectName)
                .ThenBy(department => department.ProjectCode)
                .Select(department => new DepartmentTreeRow(
                    department.ProjectCode,
                    department.ProjectName,
                    department.InverseDomainCodeNavigation
                        .Where(child => child.ProjectCode != department.ProjectCode)
                        .OrderBy(child => child.ProjectName)
                        .ThenBy(child => child.ProjectCode)
                        .Select(child => new ProjectTreeRow(
                            child.ProjectCode,
                            child.ProjectName,
                            child.SubProjects
                                .OrderBy(subProject => subProject.SubProjectName)
                                .ThenBy(subProject => subProject.SubProjectCode)
                                .ToList()))
                        .ToList()))
                .ToListAsync(ct);
        }

        public async Task<Project?> GetByIdAsync(int id, CancellationToken ct)
        {
            return await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.ProjectCode == id, ct);
        }

        public async Task<Project> CreateAsync(Project item, CancellationToken ct)
        {
            await ActiveReferences.ProjectAsync(db, item.DomainCode, null, ct);
            await ActiveReferences.VolunteerAsync(db, item.ProjectManagerCode, null, ct);
            db.Projects.Add(item);
            await db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<bool> UpdateAsync(Project item, CancellationToken ct)
        {
            Project? existing = await db.Projects.FirstOrDefaultAsync(project => project.ProjectCode == item.ProjectCode, ct);
            if (existing == null)
                return false;

            await ActiveReferences.ProjectAsync(db, item.DomainCode, existing.DomainCode, ct);
            await ActiveReferences.VolunteerAsync(db, item.ProjectManagerCode, existing.ProjectManagerCode, ct);
            bool isActive = existing.IsActive;
            db.Entry(existing).CurrentValues.SetValues(item);
            existing.IsActive = isActive; // an update never changes the active state
            await db.SaveChangesAsync(ct);
            return true;
        }

                // Removed only when it has no sub-project, no volunteering and no child project; otherwise it stays for the history
        // and is deactivated. Volunteer domains are only assignments of volunteers to the project, so they go with it.
        public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken ct)
        {
            Project? existing = await db.Projects.FirstOrDefaultAsync(project => project.ProjectCode == id, ct);
            if (existing == null)
                return DeleteOutcome.NotFound;

            // A department that marks itself by pointing DomainCode to its own code is not its own child.
            bool hasHistory = await db.SubProjects.AnyAsync(subProject => subProject.ProjectCode == id, ct)
                || await db.Volunteerings.AnyAsync(volunteering => volunteering.ProjectCode == id, ct)
                || await db.Projects.AnyAsync(project => project.DomainCode == id && project.ProjectCode != id, ct);
            if (hasHistory)
            {
                existing.IsActive = false;
                await db.SaveChangesAsync(ct);
                return DeleteOutcome.Deactivated;
            }

            List<VolunteerDomain> domains = await db.VolunteerDomains.Where(domain => domain.ProjectCode == id).ToListAsync(ct);
            db.VolunteerDomains.RemoveRange(domains);
            db.Projects.Remove(existing);
            await db.SaveChangesAsync(ct);
            return DeleteOutcome.Deleted;
        }

        public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct)
        {
            Project? existing = await db.Projects.FirstOrDefaultAsync(project => project.ProjectCode == id, ct);
            if (existing == null)
                return false;

            existing.IsActive = isActive;
            await db.SaveChangesAsync(ct);
            return true;
        }
    }
}
