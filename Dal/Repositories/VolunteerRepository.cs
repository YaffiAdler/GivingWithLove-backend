using Dal.Abstractions;
using Dal.Models;
using Dal.Paging;
using Dal.Queries;
using Microsoft.EntityFrameworkCore;

namespace Dal.Repositories
{
    public class VolunteerRepository : IVolunteerRepository, IActivatableRepository
    {
        private readonly DbManager db;

        public VolunteerRepository(DbManager db)
        {
            this.db = db;
        }

        public async Task<PagedRows<VolunteerRow>> GetPageAsync(PersonListQuery query, CancellationToken ct)
        {
            IQueryable<Volunteer> volunteers = db.Volunteers.AsNoTracking();

            if (query.ActiveOnly)
                volunteers = volunteers.Where(volunteer => volunteer.IsActive);
            if (query.Code is int code)
                volunteers = volunteers.Where(volunteer => volunteer.VolunteerCode == code);
            if (query.NameContains is string name)
                volunteers = volunteers.Where(volunteer =>
                    (volunteer.VolunteerCodeNavigation.FirstName != null && volunteer.VolunteerCodeNavigation.FirstName.Contains(name))
                    || (volunteer.VolunteerCodeNavigation.FamilyName != null && volunteer.VolunteerCodeNavigation.FamilyName.Contains(name)));

            return await volunteers.ToPagedRowsAsync(
                source => OrderBy(source, query.Sort, query.Direction),
                ToRows,
                query.Page,
                ct);
        }

        public async Task<VolunteerRow?> GetRowByIdAsync(int id, CancellationToken ct)
        {
            IQueryable<Volunteer> volunteers = db.Volunteers
                .AsNoTracking()
                .Where(volunteer => volunteer.VolunteerCode == id);

            return await ToRows(volunteers).FirstOrDefaultAsync(ct);
        }

        public async Task<Volunteer> CreateAsync(Volunteer item, CancellationToken ct)
        {
            await ActiveReferences.PositionAsync(db, item.PositionCode, null, ct);
            foreach (VolunteerDomain domain in item.VolunteerDomains)
                await ActiveReferences.ProjectAsync(db, domain.ProjectCode, null, ct);
            db.Volunteers.Add(item);
            await db.SaveChangesAsync(ct);
            return item;
        }

        // Only PositionCode is updatable: the key is the Eichud code and the personal data lives in Eichud.
        public async Task<bool> UpdateAsync(Volunteer item, CancellationToken ct)
        {
            Volunteer? existing = await db.Volunteers.FirstOrDefaultAsync(volunteer => volunteer.VolunteerCode == item.VolunteerCode, ct);
            if (existing == null)
                return false;

            await ActiveReferences.PositionAsync(db, item.PositionCode, existing.PositionCode, ct);
            existing.PositionCode = item.PositionCode;
            await db.SaveChangesAsync(ct);
            return true;
        }

                // Removed only when the volunteer has no volunteering (as volunteer or matcher), manages no project and has no task;
        // otherwise the volunteer stays for the history and is deactivated. Domains are only assignments, so they go with it.
        public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken ct)
        {
            Volunteer? existing = await db.Volunteers.FirstOrDefaultAsync(volunteer => volunteer.VolunteerCode == id, ct);
            if (existing == null)
                return DeleteOutcome.NotFound;

            bool hasHistory = await db.Volunteerings.AnyAsync(volunteering => volunteering.VolunteerCode == id || volunteering.MatcherCode == id, ct)
                || await db.Projects.AnyAsync(project => project.ProjectManagerCode == id, ct)
                || await db.VolunteeringTasks.AnyAsync(task => task.AssignedVolunteerCode == id, ct);
            if (hasHistory)
            {
                existing.IsActive = false;
                await db.SaveChangesAsync(ct);
                return DeleteOutcome.Deactivated;
            }

            List<VolunteerDomain> domains = await db.VolunteerDomains.Where(domain => domain.VolunteerCode == id).ToListAsync(ct);
            db.VolunteerDomains.RemoveRange(domains);
            db.Volunteers.Remove(existing);
            await db.SaveChangesAsync(ct);
            return DeleteOutcome.Deleted;
        }

        public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct)
        {
            Volunteer? existing = await db.Volunteers.FirstOrDefaultAsync(volunteer => volunteer.VolunteerCode == id, ct);
            if (existing == null)
                return false;

            existing.IsActive = isActive;
            await db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> UpdateVolunteerDomainsAsync(int volunteerCode, IReadOnlyCollection<int> projectCodes, CancellationToken ct)
        {
            if (!await db.Volunteers.AnyAsync(volunteer => volunteer.VolunteerCode == volunteerCode, ct))
                return false;

            HashSet<int> requestedProjectCodes = projectCodes.ToHashSet();

            List<VolunteerDomain> existingDomains = await db.VolunteerDomains
                .Where(domain => domain.VolunteerCode == volunteerCode)
                .ToListAsync(ct);

            HashSet<int> existingProjectCodes = existingDomains
                .Select(domain => domain.ProjectCode)
                .ToHashSet();

            IEnumerable<int> projectCodesToAdd = requestedProjectCodes.Except(existingProjectCodes);
            IEnumerable<VolunteerDomain> domainsToRemove = existingDomains.Where(domain => !requestedProjectCodes.Contains(domain.ProjectCode));

            // Only the projects the volunteer is newly assigned to must be active; existing assignments stay as they are.
            projectCodesToAdd = projectCodesToAdd.ToList();
            foreach (int projectCode in projectCodesToAdd)
                await ActiveReferences.ProjectAsync(db, projectCode, null, ct);

            foreach (int projectCode in projectCodesToAdd)
            {
                db.VolunteerDomains.Add(new VolunteerDomain
                {
                    VolunteerCode = volunteerCode,
                    ProjectCode = projectCode
                });
            }

            db.VolunteerDomains.RemoveRange(domainsToRemove);

            await db.SaveChangesAsync(ct);
            return true;
        }

        // Every order ends with the key so that rows with equal names keep a stable position across pages.
        private static IOrderedQueryable<Volunteer> OrderBy(IQueryable<Volunteer> volunteers, PersonSort sort, SortDirection direction)
        {
            return sort switch
            {
                PersonSort.Name => volunteers
                    .OrderByDirection(volunteer => volunteer.VolunteerCodeNavigation.FamilyName, direction)
                    .ThenByDirection(volunteer => volunteer.VolunteerCodeNavigation.FirstName, direction)
                    .ThenBy(volunteer => volunteer.VolunteerCode),
                PersonSort.Code => volunteers.OrderByDirection(volunteer => volunteer.VolunteerCode, direction),
                _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, null)
            };
        }

        // One SQL query: Eichud and Position are joined, and the domain project codes come from a joined collection.
        private static IQueryable<VolunteerRow> ToRows(IQueryable<Volunteer> volunteers)
        {
            return volunteers.Select(volunteer => new VolunteerRow(
                volunteer.VolunteerCode,
                volunteer.VolunteerCodeNavigation.FirstName,
                volunteer.VolunteerCodeNavigation.FamilyName,
                volunteer.PositionCode,
                volunteer.PositionCodeNavigation == null ? null : volunteer.PositionCodeNavigation.PositionName,
                // Distinct: VolunteerDomains has duplicate (volunteer, project) rows and no unique constraint.
                volunteer.VolunteerDomains
                    .Select(domain => domain.ProjectCode)
                    .Distinct()
                    .OrderBy(projectCode => projectCode)
                    .ToList(),
                volunteer.VolunteerCodeNavigation.Tohar,
                volunteer.VolunteerCodeNavigation.Ending,
                volunteer.VolunteerCodeNavigation.FathersName,
                volunteer.VolunteerCodeNavigation.Shtibel,
                volunteer.VolunteerCodeNavigation.Street,
                volunteer.VolunteerCodeNavigation.House,
                volunteer.VolunteerCodeNavigation.City,
                volunteer.VolunteerCodeNavigation.ZipCode,
                volunteer.VolunteerCodeNavigation.HousePhone,
                volunteer.VolunteerCodeNavigation.CellPhone,
                volunteer.VolunteerCodeNavigation.Shver,
                volunteer.IsActive));
        }
    }
}
