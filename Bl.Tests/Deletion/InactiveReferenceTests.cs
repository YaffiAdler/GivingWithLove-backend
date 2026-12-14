using Bl.Dtos.SubProject;
using Bl.Dtos.Volunteer;
using Bl.Dtos.Volunteering;
using Bl.Services;
using Bl.Tests.Stats;
using Dal.Abstractions;
using Dal.Models;
using Dal.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Bl.Tests.Deletion
{
    // New data may not point to a deactivated item; data that already points to it can still be edited.
    public sealed class InactiveReferenceTests : IDisposable
    {
        private static readonly DateOnly Day = new DateOnly(2026, 5, 1);

        private readonly StatsTestDatabase database = new StatsTestDatabase();
        private readonly DbManager db;
        private readonly VolunteeringService volunteerings;
        private readonly SubProjectService subProjects;
        private readonly VolunteerService volunteers;

        public InactiveReferenceTests()
        {
            db = database.CreateContext();
            volunteerings = new VolunteeringService(new VolunteeringRepository(db));
            subProjects = new SubProjectService(new SubProjectRepository(db));
            volunteers = new VolunteerService(new VolunteerRepository(db));
        }

        public void Dispose()
        {
            db.Dispose();
            database.Dispose();
        }

        [Fact]
        public async Task CreateVolunteering_OnActiveItems_Works()
        {
            VolunteeringDto created = await volunteerings.CreateAsync(
                new CreateVolunteeringDto(Day, 1, 2, null, 11, 100), CancellationToken.None);

            Assert.Equal(11, created.ProjectCode);
        }

        [Fact]
        public async Task CreateVolunteering_OnInactiveProject_IsRejectedAndNothingIsSaved()
        {
            await DeactivateProjectAsync(11);
            int before = await db.Volunteerings.CountAsync();

            InactiveReferenceException error = await Assert.ThrowsAsync<InactiveReferenceException>(() =>
                volunteerings.CreateAsync(new CreateVolunteeringDto(Day, 1, null, null, 11, null), CancellationToken.None));

            Assert.Equal(nameof(Project), error.EntityName);
            Assert.Equal(11, error.Id);
            Assert.Equal(before, await db.Volunteerings.CountAsync());
        }

        [Fact]
        public async Task CreateVolunteering_OnInactiveSubProject_IsRejected()
        {
            (await db.SubProjects.FindAsync(100))!.IsActive = false;
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<InactiveReferenceException>(() =>
                volunteerings.CreateAsync(new CreateVolunteeringDto(Day, 1, null, null, 11, 100), CancellationToken.None));
        }

        [Theory]
        [InlineData(true)]  // as the volunteer
        [InlineData(false)] // as the matcher
        public async Task CreateVolunteering_WithInactiveVolunteer_IsRejected(bool asVolunteer)
        {
            await volunteers.DeleteAsync(1, CancellationToken.None); // has history, so it is deactivated

            CreateVolunteeringDto dto = asVolunteer
                ? new CreateVolunteeringDto(Day, 1, null, null, 11, null)
                : new CreateVolunteeringDto(Day, 2, 1, null, 11, null);

            await Assert.ThrowsAsync<InactiveReferenceException>(() => volunteerings.CreateAsync(dto, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateVolunteering_ToAnInactiveProject_IsRejected()
        {
            await DeactivateProjectAsync(21);
            Volunteering existing = await db.Volunteerings.AsNoTracking().SingleAsync(v => v.VolunteeringCode == 1);

            await Assert.ThrowsAsync<InactiveReferenceException>(() => volunteerings.UpdateAsync(
                new UpdateVolunteeringDto(1, existing.DateOfVolunteering, existing.VolunteerCode, existing.MatcherCode, existing.PoorManCode, 21, null),
                CancellationToken.None));
        }

        [Fact]
        public async Task UpdateVolunteering_KeepingAnOldInactiveProject_StillWorks()
        {
            await DeactivateProjectAsync(11);
            Volunteering existing = await db.Volunteerings.AsNoTracking().SingleAsync(v => v.VolunteeringCode == 1);

            await volunteerings.UpdateAsync(
                new UpdateVolunteeringDto(1, Day, existing.VolunteerCode, existing.MatcherCode, existing.PoorManCode, existing.ProjectCode, existing.SubProjectCode),
                CancellationToken.None);

            Assert.Equal(Day, (await db.Volunteerings.AsNoTracking().SingleAsync(v => v.VolunteeringCode == 1)).DateOfVolunteering);
        }

        [Fact]
        public async Task CreateSubProject_UnderAnInactiveProject_IsRejected()
        {
            await DeactivateProjectAsync(11);

            await Assert.ThrowsAsync<InactiveReferenceException>(() =>
                subProjects.CreateAsync(new CreateSubProjectDto(11, "x", null, null), CancellationToken.None));
        }

        [Fact]
        public async Task AssignDomain_ToAnInactiveProject_IsRejected_ButKeepingTheExistingOneIsFine()
        {
            db.VolunteerDomains.Add(new VolunteerDomain { VolunteerCode = 1, ProjectCode = 11 });
            await db.SaveChangesAsync();
            await DeactivateProjectAsync(11);
            await DeactivateProjectAsync(21);

            await volunteers.UpdateVolunteerDomainsAsync(new UpdateVolunteerDomainsDto { VolunteerCode = 1, ProjectCodes = [11] }, CancellationToken.None);
            await Assert.ThrowsAsync<InactiveReferenceException>(() =>
                volunteers.UpdateVolunteerDomainsAsync(new UpdateVolunteerDomainsDto { VolunteerCode = 1, ProjectCodes = [11, 21] }, CancellationToken.None));
        }

        [Fact]
        public async Task CreateVolunteer_WithAnInactivePosition_IsRejected()
        {
            Position position = new Position { PositionName = "p", IsActive = false };
            db.Positions.Add(position);
            db.Eichuds.Add(new Eichud { EichudCode = 5, FirstName = "a", FamilyName = "b" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<InactiveReferenceException>(() =>
                volunteers.CreateAsync(new CreateVolunteerDto { VolunteerCode = 5, PositionCode = position.PositionCode }, CancellationToken.None));
        }

        private async Task DeactivateProjectAsync(int projectCode)
        {
            (await db.Projects.FindAsync(projectCode))!.IsActive = false;
            await db.SaveChangesAsync();
        }
    }
}
