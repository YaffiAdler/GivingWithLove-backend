using Dal.Abstractions;
using Dal.Models;
using Microsoft.EntityFrameworkCore;

namespace Dal.Repositories
{
    // Rejects a reference to a deactivated item. Only a reference that is new or changed is checked:
    // pass the value the row already has as "current", so an old record that points to an item deactivated
    // later can still be edited without touching that reference. A code that does not exist is left to the foreign key.
    internal static class ActiveReferences
    {
        public static async Task ProjectAsync(DbManager db, int? code, int? current, CancellationToken ct)
        {
            if (code is int id && id != current
                && await db.Projects.AnyAsync(project => project.ProjectCode == id && !project.IsActive, ct))
                throw new InactiveReferenceException(nameof(Project), id);
        }

        public static async Task SubProjectAsync(DbManager db, int? code, int? current, CancellationToken ct)
        {
            if (code is int id && id != current
                && await db.SubProjects.AnyAsync(subProject => subProject.SubProjectCode == id && !subProject.IsActive, ct))
                throw new InactiveReferenceException(nameof(SubProject), id);
        }

        public static async Task VolunteerAsync(DbManager db, int? code, int? current, CancellationToken ct)
        {
            if (code is int id && id != current
                && await db.Volunteers.AnyAsync(volunteer => volunteer.VolunteerCode == id && !volunteer.IsActive, ct))
                throw new InactiveReferenceException(nameof(Volunteer), id);
        }

        public static async Task PositionAsync(DbManager db, int? code, int? current, CancellationToken ct)
        {
            if (code is int id && id != current
                && await db.Positions.AnyAsync(position => position.PositionCode == id && !position.IsActive, ct))
                throw new InactiveReferenceException(nameof(Position), id);
        }
    }
}
