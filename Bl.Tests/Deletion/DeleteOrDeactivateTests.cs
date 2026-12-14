using Bl.Dtos.Common;
using Bl.Dtos.Position;
using Bl.Exceptions;
using Bl.Services;
using Bl.Tests.Stats;
using Dal.Models;
using Dal.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Bl.Tests.Deletion
{
    // An item nothing refers to is removed; an item that other data refers to is kept and deactivated.
    public sealed class DeleteOrDeactivateTests : IDisposable
    {
        private readonly StatsTestDatabase database = new StatsTestDatabase();
        private readonly DbManager db;
        private readonly PositionService positions;
        private readonly SubProjectService subProjects;
        private readonly ProjectService projects;
        private readonly VolunteerService volunteers;

        public DeleteOrDeactivateTests()
        {
            db = database.CreateContext();
            positions = new PositionService(new PositionRepository(db));
            subProjects = new SubProjectService(new SubProjectRepository(db));
            projects = new ProjectService(new ProjectRepository(db));
            volunteers = new VolunteerService(new VolunteerRepository(db));
        }

        public void Dispose()
        {
            db.Dispose();
            database.Dispose();
        }

        [Fact]
        public async Task Position_NobodyHoldsIt_IsDeleted()
        {
            Position position = await AddPositionAsync();

            DeleteResult result = await positions.DeleteAsync(position.PositionCode, CancellationToken.None);

            Assert.Equal(DeleteResult.Deleted, result);
            Assert.False(await db.Positions.AnyAsync(p => p.PositionCode == position.PositionCode));
        }

        [Fact]
        public async Task Position_HeldByVolunteer_IsDeactivatedAndKept()
        {
            Position position = await AddPositionAsync();
            (await db.Volunteers.FindAsync(1))!.PositionCode = position.PositionCode;
            await db.SaveChangesAsync();

            DeleteResult result = await positions.DeleteAsync(position.PositionCode, CancellationToken.None);

            Assert.Equal(DeleteResult.Deactivated, result);
            Assert.False((await db.Positions.AsNoTracking().SingleAsync(p => p.PositionCode == position.PositionCode)).IsActive);
        }

        [Fact]
        public async Task Position_Missing_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => positions.DeleteAsync(999, CancellationToken.None));
        }

        [Fact]
        public async Task Activate_BringsBackADeactivatedItem_AndUpdateDoesNotChangeTheState()
        {
            Position position = await AddPositionAsync();
            (await db.Volunteers.FindAsync(1))!.PositionCode = position.PositionCode;
            await db.SaveChangesAsync();
            await positions.DeleteAsync(position.PositionCode, CancellationToken.None);

            await positions.UpdateAsync(new UpdatePositionDto(position.PositionCode, "renamed"), CancellationToken.None);
            Assert.False((await db.Positions.AsNoTracking().SingleAsync(p => p.PositionCode == position.PositionCode)).IsActive);

            await positions.ActivateAsync(position.PositionCode, CancellationToken.None);
            Assert.True((await db.Positions.AsNoTracking().SingleAsync(p => p.PositionCode == position.PositionCode)).IsActive);
        }

        [Fact]
        public async Task GetAll_ActiveOnly_HidesDeactivatedItems()
        {
            Position position = await AddPositionAsync();
            (await db.Volunteers.FindAsync(1))!.PositionCode = position.PositionCode;
            await db.SaveChangesAsync();
            await positions.DeleteAsync(position.PositionCode, CancellationToken.None);

            List<PositionDto> all = await positions.GetAllAsync(activeOnly: false, CancellationToken.None);
            List<PositionDto> active = await positions.GetAllAsync(activeOnly: true, CancellationToken.None);

            Assert.Contains(all, p => p.PositionCode == position.PositionCode && !p.IsActive);
            Assert.DoesNotContain(active, p => p.PositionCode == position.PositionCode);
        }

        [Fact]
        public async Task SubProject_WithVolunteerings_IsDeactivated()
        {
            DeleteResult result = await subProjects.DeleteAsync(100, CancellationToken.None);

            Assert.Equal(DeleteResult.Deactivated, result);
            Assert.False((await db.SubProjects.AsNoTracking().SingleAsync(s => s.SubProjectCode == 100)).IsActive);
        }

        [Fact]
        public async Task SubProject_WithOnlyATask_IsDeactivated()
        {
            SubProject subProject = new SubProject { ProjectCode = 11, SubProjectName = "x" };
            db.SubProjects.Add(subProject);
            await db.SaveChangesAsync();
            db.VolunteeringTasks.Add(new VolunteeringTask { SubProjectCode = subProject.SubProjectCode, Title = "t", ScheduledAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deactivated, await subProjects.DeleteAsync(subProject.SubProjectCode, CancellationToken.None));
        }

        [Fact]
        public async Task SubProject_Unused_IsDeleted()
        {
            SubProject subProject = new SubProject { ProjectCode = 11, SubProjectName = "x" };
            db.SubProjects.Add(subProject);
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deleted, await subProjects.DeleteAsync(subProject.SubProjectCode, CancellationToken.None));
            Assert.False(await db.SubProjects.AnyAsync(s => s.SubProjectCode == subProject.SubProjectCode));
        }

        [Theory]
        [InlineData(11)] // has sub-projects and volunteerings
        [InlineData(10)] // department with a child project
        [InlineData(20)] // self-parented department that has a volunteering
        public async Task Project_WithHistory_IsDeactivated(int projectCode)
        {
            Assert.Equal(DeleteResult.Deactivated, await projects.DeleteAsync(projectCode, CancellationToken.None));
            Assert.False((await db.Projects.AsNoTracking().SingleAsync(p => p.ProjectCode == projectCode)).IsActive);
        }

        [Fact]
        public async Task Project_Unused_IsDeletedTogetherWithItsVolunteerDomains()
        {
            Project project = new Project { ProjectName = "x", DomainCode = 10 };
            db.Projects.Add(project);
            await db.SaveChangesAsync();
            db.VolunteerDomains.Add(new VolunteerDomain { VolunteerCode = 1, ProjectCode = project.ProjectCode });
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deleted, await projects.DeleteAsync(project.ProjectCode, CancellationToken.None));
            Assert.False(await db.Projects.AnyAsync(p => p.ProjectCode == project.ProjectCode));
            Assert.False(await db.VolunteerDomains.AnyAsync(d => d.ProjectCode == project.ProjectCode));
        }

        [Theory]
        [InlineData(1)] // volunteer in volunteerings
        [InlineData(3)] // volunteer in a volunteering with no project
        public async Task Volunteer_WithVolunteerings_IsDeactivated(int volunteerCode)
        {
            Assert.Equal(DeleteResult.Deactivated, await volunteers.DeleteAsync(volunteerCode, CancellationToken.None));
            Assert.False((await db.Volunteers.AsNoTracking().SingleAsync(v => v.VolunteerCode == volunteerCode)).IsActive);
        }

        [Fact]
        public async Task Volunteer_OnlyAMatcher_IsDeactivated()
        {
            db.Eichuds.Add(new Eichud { EichudCode = 5, FirstName = "a", FamilyName = "b" });
            db.Volunteers.Add(new Volunteer { VolunteerCode = 5 });
            await db.SaveChangesAsync();
            (await db.Volunteerings.FindAsync(5))!.MatcherCode = 5;
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deactivated, await volunteers.DeleteAsync(5, CancellationToken.None));
        }

        [Fact]
        public async Task Volunteer_ManagingAProject_IsDeactivated()
        {
            db.Eichuds.Add(new Eichud { EichudCode = 5, FirstName = "a", FamilyName = "b" });
            db.Volunteers.Add(new Volunteer { VolunteerCode = 5 });
            await db.SaveChangesAsync();
            (await db.Projects.FindAsync(11))!.ProjectManagerCode = 5;
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deactivated, await volunteers.DeleteAsync(5, CancellationToken.None));
        }

        [Fact]
        public async Task Volunteer_NoHistory_IsDeletedTogetherWithDomains_AndTheEichudPersonStays()
        {
            db.Eichuds.Add(new Eichud { EichudCode = 5, FirstName = "a", FamilyName = "b" });
            db.Volunteers.Add(new Volunteer { VolunteerCode = 5 });
            await db.SaveChangesAsync();
            db.VolunteerDomains.Add(new VolunteerDomain { VolunteerCode = 5, ProjectCode = 11 });
            await db.SaveChangesAsync();

            Assert.Equal(DeleteResult.Deleted, await volunteers.DeleteAsync(5, CancellationToken.None));
            Assert.False(await db.Volunteers.AnyAsync(v => v.VolunteerCode == 5));
            Assert.False(await db.VolunteerDomains.AnyAsync(d => d.VolunteerCode == 5));
            Assert.True(await db.Eichuds.AnyAsync(e => e.EichudCode == 5));
        }

        [Fact]
        public async Task Volunteer_ActiveOnlyList_HidesDeactivatedVolunteers()
        {
            await volunteers.DeleteAsync(1, CancellationToken.None);

            PagedResult<Bl.Dtos.Volunteer.VolunteerDto> all = await volunteers.GetPageAsync(new PageQueryDto(), CancellationToken.None);
            PagedResult<Bl.Dtos.Volunteer.VolunteerDto> active = await volunteers.GetPageAsync(new PageQueryDto { ActiveOnly = true }, CancellationToken.None);

            Assert.Contains(all.Items, v => v.VolunteerCode == 1 && !v.IsActive);
            Assert.DoesNotContain(active.Items, v => v.VolunteerCode == 1);
        }

        private async Task<Position> AddPositionAsync()
        {
            Position position = new Position { PositionName = "p" };
            db.Positions.Add(position);
            await db.SaveChangesAsync();
            return position;
        }
    }
}
