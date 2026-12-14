using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Dal.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dal.Seeding;

// Fills an empty database with fake, deterministic development data at production-like volume.
// Run it only through the --seed-dev-data switch of Web; it never deletes anything.
public sealed class DevDataSeeder
{
    // A fixed seed and a fixed end date make every run on a newly created database produce the same rows.
    // Identity values are not rolled back by SQL Server, so on a database that had rows (or a failed run) the generated
    // keys shift, and the rows that reference them change with them.
    private const int RandomSeed = 20261202;
    private static readonly DateOnly LastVolunteeringDate = new(2026, 12, 1);
    private const int HistoryYears = 5;

    private const int EichudCount = 20_000;
    private const int FirstEichudCode = 100_001;
    private const int VolunteerCount = 3_000;
    private const int VolunteeringCount = 100_000;
    private const int BatchSize = 5_000;

    private const double InactiveShare = 0.05;
    private const double MissingSubProjectShare = 0.065;
    private const double MissingMatcherShare = 0.08;
    private const double MissingPoorManShare = 0.05;
    private const double DomainProjectShare = 0.8;
    private const int LegacyDepartmentCount = 2;

    private const int OpenTaskCount = 120;
    private const int AssignedTaskCount = 100;
    private const int CancelledTaskCount = 80;
    // Every n-th volunteering gets a Done task, about 100 in total.
    private const int DoneTaskEvery = 1_000;
    private const int SyncRunCount = 5;

    private readonly DbManager db;
    private readonly ILogger<DevDataSeeder> logger;
    private readonly Random random = new(RandomSeed);

    public DevDataSeeder(DbManager db, ILogger<DevDataSeeder> logger)
    {
        this.db = db;
        this.logger = logger;
    }

    // Returns false, without writing anything, when the database is not migrated or already has data.
    public async Task<bool> SeedAsync(CancellationToken ct)
    {
        IEnumerable<string> pendingMigrations = await db.Database.GetPendingMigrationsAsync(ct);
        if (pendingMigrations.Any())
        {
            logger.LogError("The database has pending migrations ({Migrations}). Run 'dotnet ef database update' first.",
                string.Join(", ", pendingMigrations));
            return false;
        }

        if (await db.Eichuds.AnyAsync(ct))
        {
            logger.LogError("The database already has Eichud rows. The seed runs only on an empty database; nothing was changed.");
            return false;
        }

        Stopwatch stopwatch = Stopwatch.StartNew();
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        // One transaction: a failed run leaves no rows behind. The identity counters it used are not rolled back,
        // so for the same keys as every other run, drop and recreate the database before seeding again.
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            List<Position> positions = await SeedPositionsAsync(ct);
            List<Eichud> people = await SeedEichudAsync(ct);
            List<Volunteer> volunteers = await SeedVolunteersAsync(people, positions, ct);
            ProjectCatalog catalog = await SeedProjectsAsync(volunteers, ct);
            Dictionary<int, List<Project>> domainsByVolunteer = await SeedVolunteerDomainsAsync(volunteers, catalog, ct);
            await SeedVolunteeringsAsync(people, volunteers, catalog, domainsByVolunteer, ct);
            await SeedTasksAsync(people, volunteers, catalog, ct);
            await SeedSyncRunsAsync(ct);

            await transaction.CommitAsync(ct);
        }

        stopwatch.Stop();
        logger.LogInformation("Development data seeded in {Seconds:F1} s.", stopwatch.Elapsed.TotalSeconds);
        await LogRowCountsAsync(ct);
        return true;
    }

    private async Task<List<Position>> SeedPositionsAsync(CancellationToken ct)
    {
        List<Position> positions = FakeCommunityData.PositionNames
            .Select(name => new Position { PositionName = name })
            .ToList();
        await SaveBatchAsync(positions, ct);
        return positions;
    }

    private async Task<List<Eichud>> SeedEichudAsync(CancellationToken ct)
    {
        DateTime syncedAt = LastVolunteeringDate.ToDateTime(new TimeOnly(3, 0));
        var people = new List<Eichud>(EichudCount);
        for (int index = 0; index < EichudCount; index++)
        {
            CityInfo city = Pick(FakeCommunityData.Cities);
            var person = new Eichud
            {
                EichudCode = FirstEichudCode + index,
                Tohar = Pick(FakeCommunityData.Titles),
                FirstName = Pick(FakeCommunityData.FirstNames),
                FamilyName = Pick(FakeCommunityData.FamilyNames),
                Ending = Pick(FakeCommunityData.Endings),
                FathersName = Pick(FakeCommunityData.FirstNames),
                Shtibel = Chance(0.02) ? null : Pick(FakeCommunityData.Shtibels),
                Street = Pick(FakeCommunityData.Streets),
                House = random.Next(1, 121).ToString(),
                City = city.Name,
                ZipCode = Chance(0.03) ? null : city.ZipCodeBase + random.Next(0, 9_999),
                HousePhone = Chance(0.15) ? null : FakeHousePhone(city),
                CellPhone = Chance(0.04) ? null : FakeCellPhone(),
                Shver = Chance(0.06) ? null : $"ר' {Pick(FakeCommunityData.FirstNames)} {Pick(FakeCommunityData.FamilyNames)}",
                SourceUpdatedAt = syncedAt.AddDays(-random.Next(0, 365)),
                IsActiveInSource = !Chance(0.02)
            };
            person.SourceHash = SourceHashOf(person);
            people.Add(person);
        }

        await SaveInBatchesAsync(people, ct);
        return people;
    }

    private async Task<List<Volunteer>> SeedVolunteersAsync(List<Eichud> people, List<Position> positions, CancellationToken ct)
    {
        Position permanent = positions[0];
        var volunteers = Shuffle(people)
            .Take(VolunteerCount)
            .Select(person => new Volunteer
            {
                VolunteerCode = person.EichudCode,
                PositionCode = PickPosition(positions, permanent)?.PositionCode
            })
            .ToList();
        MarkInactive(volunteers, volunteer => volunteer.IsActive = false);

        await SaveInBatchesAsync(volunteers, ct);
        return volunteers;
    }

    private Position? PickPosition(List<Position> positions, Position permanent)
    {
        double roll = random.NextDouble();
        return roll switch
        {
            < 0.03 => null,
            < 0.63 => permanent,
            _ => positions[random.Next(1, positions.Count)]
        };
    }

    private async Task<ProjectCatalog> SeedProjectsAsync(List<Volunteer> volunteers, CancellationToken ct)
    {
        var departments = FakeCommunityData.Departments
            .Select(template => new Project { ProjectName = template.Name, ProjectManagerCode = Pick(volunteers).VolunteerCode })
            .ToList();
        await SaveBatchAsync(departments, ct);

        // The original data marks some departments by pointing DomainCode to themselves; keep both forms covered.
        foreach (Project department in departments.Take(LegacyDepartmentCount))
        {
            department.DomainCode = department.ProjectCode;
            db.Projects.Update(department);
        }
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        var projects = new List<Project>();
        var subProjectTemplates = new List<(Project Project, string Name)>();
        for (int departmentIndex = 0; departmentIndex < departments.Count; departmentIndex++)
        {
            foreach (ProjectTemplate template in FakeCommunityData.Departments[departmentIndex].Projects)
            {
                var project = new Project
                {
                    ProjectName = template.Name,
                    DomainCode = departments[departmentIndex].ProjectCode,
                    ProjectManagerCode = Chance(0.2) ? null : Pick(volunteers).VolunteerCode
                };
                projects.Add(project);
                subProjectTemplates.AddRange(template.SubProjects.Select(name => (project, name)));
            }
        }
        MarkInactive(projects, project => project.IsActive = false);
        await SaveBatchAsync(projects, ct);

        var subProjects = subProjectTemplates
            .Select(template => new SubProject
            {
                ProjectCode = template.Project.ProjectCode,
                SubProjectName = template.Name,
                // Minutes per volunteering, in quarters of an hour.
                EstimatedTime = random.Next(2, 17) * 15,
                // Shekels per volunteering; some activities cost nothing.
                EstimatedCost = Chance(0.2) ? 0 : random.Next(1, 41) * 10
            })
            .ToList();
        MarkInactive(subProjects, subProject => subProject.IsActive = false);
        await SaveBatchAsync(subProjects, ct);

        return new ProjectCatalog(projects, subProjects, random);
    }

    private async Task<Dictionary<int, List<Project>>> SeedVolunteerDomainsAsync(
        List<Volunteer> volunteers, ProjectCatalog catalog, CancellationToken ct)
    {
        var domainsByVolunteer = new Dictionary<int, List<Project>>(volunteers.Count);
        var links = new List<VolunteerDomain>();
        foreach (Volunteer volunteer in volunteers)
        {
            int domainCount = random.Next(1, 4);
            var domains = new List<Project>(domainCount);
            while (domains.Count < domainCount)
            {
                Project project = catalog.PickWeightedProject();
                if (!domains.Contains(project))
                {
                    domains.Add(project);
                }
            }

            domainsByVolunteer.Add(volunteer.VolunteerCode, domains);
            links.AddRange(domains.Select(project => new VolunteerDomain
            {
                VolunteerCode = volunteer.VolunteerCode,
                ProjectCode = project.ProjectCode
            }));
        }

        await SaveInBatchesAsync(links, ct);
        return domainsByVolunteer;
    }

    private async Task SeedVolunteeringsAsync(List<Eichud> people, List<Volunteer> volunteers, ProjectCatalog catalog,
        Dictionary<int, List<Project>> domainsByVolunteer, CancellationToken ct)
    {
        // A few volunteers do most of the work, as in a real organization.
        List<Volunteer> byActivity = Shuffle(volunteers);
        int historyDays = LastVolunteeringDate.DayNumber - LastVolunteeringDate.AddYears(-HistoryYears).DayNumber;

        var batch = new List<Volunteering>(BatchSize);
        for (int index = 0; index < VolunteeringCount; index++)
        {
            Volunteer volunteer = byActivity[(int)(byActivity.Count * Math.Pow(random.NextDouble(), 2))];
            Project project = Chance(DomainProjectShare)
                ? Pick(domainsByVolunteer[volunteer.VolunteerCode])
                : catalog.PickWeightedProject();
            SubProject? subProject = Chance(MissingSubProjectShare) ? null : catalog.PickSubProject(project);
            Volunteer? matcher = Chance(MissingMatcherShare) ? null : PickOther(volunteers, volunteer.VolunteerCode);
            Eichud? poorMan = Chance(MissingPoorManShare) ? null : Pick(people);

            batch.Add(new Volunteering
            {
                // Weighted toward recent years: the organization grows.
                DateOfVolunteering = NotOnShabbat(LastVolunteeringDate.AddDays(-(int)(historyDays * Math.Pow(random.NextDouble(), 1.3)))),
                VolunteerCode = volunteer.VolunteerCode,
                MatcherCode = matcher?.VolunteerCode,
                PoorManCode = poorMan?.EichudCode == volunteer.VolunteerCode ? null : poorMan?.EichudCode,
                ProjectCode = project.ProjectCode,
                SubProjectCode = subProject?.SubProjectCode
            });

            if (batch.Count == BatchSize)
            {
                await SaveBatchAsync(batch, ct);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            await SaveBatchAsync(batch, ct);
        }
    }

    private async Task SeedTasksAsync(List<Eichud> people, List<Volunteer> volunteers, ProjectCatalog catalog, CancellationToken ct)
    {
        List<Volunteer> activeVolunteers = volunteers.Where(volunteer => volunteer.IsActive).ToList();
        List<SubProject> activeSubProjects = catalog.SubProjects.Where(subProject => subProject.IsActive).ToList();
        DateTime now = LastVolunteeringDate.ToDateTime(new TimeOnly(12, 0));
        var tasks = new List<VolunteeringTask>();

        for (int index = 0; index < OpenTaskCount; index++)
        {
            tasks.Add(NewTask(Pick(activeSubProjects), people, UpcomingTime(now), now, VolunteeringTaskStatus.Open, assignee: null));
        }

        for (int index = 0; index < AssignedTaskCount; index++)
        {
            tasks.Add(NewTask(Pick(activeSubProjects), people, UpcomingTime(now), now, VolunteeringTaskStatus.Assigned,
                Pick(activeVolunteers).VolunteerCode));
        }

        for (int index = 0; index < CancelledTaskCount; index++)
        {
            DateTime scheduledAt = now.AddDays(-random.Next(1, 365 * HistoryYears)).Date.AddHours(random.Next(8, 21));
            tasks.Add(NewTask(Pick(catalog.SubProjects), people, scheduledAt, now, VolunteeringTaskStatus.Cancelled,
                Chance(0.5) ? Pick(volunteers).VolunteerCode : null));
        }

        // A Done task matches the volunteering it produced: same activity, volunteer, person and day.
        // The inner join skips volunteerings without a sub-project and yields a non-nullable sub-project code.
        var doneVolunteerings = await (
                from volunteering in db.Volunteerings.AsNoTracking()
                join subProject in db.SubProjects.AsNoTracking()
                    on volunteering.SubProjectCode equals (int?)subProject.SubProjectCode
                where volunteering.VolunteeringCode % DoneTaskEvery == 0 && volunteering.VolunteerCode != null
                orderby volunteering.VolunteeringCode
                select new
                {
                    volunteering.VolunteeringCode,
                    volunteering.DateOfVolunteering,
                    volunteering.VolunteerCode,
                    volunteering.PoorManCode,
                    subProject.SubProjectCode
                })
            .ToListAsync(ct);
        Dictionary<int, SubProject> subProjectsByCode = catalog.SubProjects.ToDictionary(subProject => subProject.SubProjectCode);
        foreach (var volunteering in doneVolunteerings)
        {
            SubProject subProject = subProjectsByCode[volunteering.SubProjectCode];
            DateTime scheduledAt = volunteering.DateOfVolunteering.ToDateTime(new TimeOnly(random.Next(8, 21), 0));
            VolunteeringTask task = NewTask(subProject, people, scheduledAt, now, VolunteeringTaskStatus.Done, volunteering.VolunteerCode);
            task.PoorManCode = volunteering.PoorManCode;
            task.CompletedAt = scheduledAt.AddMinutes(subProject.EstimatedTime ?? 60);
            task.VolunteeringCode = volunteering.VolunteeringCode;
            tasks.Add(task);
        }

        await SaveBatchAsync(tasks, ct);
    }

    private VolunteeringTask NewTask(SubProject subProject, List<Eichud> people, DateTime scheduledAt, DateTime now,
        VolunteeringTaskStatus status, int? assignee)
    {
        Eichud person = Pick(people);
        DateTime createdAt = scheduledAt.AddDays(-random.Next(1, 15));
        return new VolunteeringTask
        {
            SubProjectCode = subProject.SubProjectCode,
            Title = $"{subProject.SubProjectName} - משפחת {person.FamilyName}",
            Description = Chance(0.5) ? null : "משימת דמה לבדיקות",
            ScheduledAt = scheduledAt,
            FromLocation = Chance(0.4) ? null : $"{Pick(FakeCommunityData.Streets)} {random.Next(1, 121)}, {person.City}",
            ToLocation = Chance(0.6) ? null : $"{Pick(FakeCommunityData.Streets)} {random.Next(1, 121)}, {Pick(FakeCommunityData.Cities).Name}",
            PoorManCode = person.EichudCode,
            AssignedVolunteerCode = assignee,
            Status = status,
            CreatedBy = Pick(FakeCommunityData.TaskCoordinators),
            CreatedAt = createdAt < now ? createdAt : now
        };
    }

    private async Task SeedSyncRunsAsync(CancellationToken ct)
    {
        DateTime lastRun = LastVolunteeringDate.ToDateTime(new TimeOnly(3, 0));
        var runs = new List<EichudSyncRun>(SyncRunCount);
        for (int index = SyncRunCount - 1; index >= 0; index--)
        {
            DateTime startedAt = lastRun.AddDays(-7 * index);
            bool isFirst = index == SyncRunCount - 1;
            bool failed = index == 1;
            runs.Add(new EichudSyncRun
            {
                StartedAt = startedAt,
                FinishedAt = startedAt.AddMinutes(isFirst ? 14 : random.Next(1, 4)),
                AddedCount = failed ? 0 : isFirst ? EichudCount : random.Next(5, 40),
                UpdatedCount = failed || isFirst ? 0 : random.Next(20, 200),
                RemovedCount = failed || isFirst ? 0 : random.Next(0, 10),
                Error = failed ? "The external registry did not respond (fake run)." : null
            });
        }

        await SaveBatchAsync(runs, ct);
    }

    private async Task SaveInBatchesAsync<TEntity>(List<TEntity> entities, CancellationToken ct) where TEntity : class
    {
        foreach (TEntity[] batch in entities.Chunk(BatchSize))
        {
            await SaveBatchAsync(batch, ct);
        }
    }

    // The entities keep their generated keys after the tracker is cleared, so later steps can reference them.
    private async Task SaveBatchAsync<TEntity>(IEnumerable<TEntity> entities, CancellationToken ct) where TEntity : class
    {
        db.Set<TEntity>().AddRange(entities);
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }

    private async Task LogRowCountsAsync(CancellationToken ct)
    {
        logger.LogInformation(
            "Rows: Positions {Positions}, Eichud {Eichud}, Volunteers {Volunteers}, Projects {Projects}, SubProjects {SubProjects}, " +
            "VolunteerDomains {VolunteerDomains}, Volunteerings {Volunteerings}, VolunteeringTasks {Tasks}, EichudSyncRuns {SyncRuns}.",
            await db.Positions.CountAsync(ct),
            await db.Eichuds.CountAsync(ct),
            await db.Volunteers.CountAsync(ct),
            await db.Projects.CountAsync(ct),
            await db.SubProjects.CountAsync(ct),
            await db.VolunteerDomains.CountAsync(ct),
            await db.Volunteerings.CountAsync(ct),
            await db.VolunteeringTasks.CountAsync(ct),
            await db.EichudSyncRuns.CountAsync(ct));
    }

    private void MarkInactive<TEntity>(List<TEntity> entities, Action<TEntity> deactivate)
    {
        int inactiveCount = (int)Math.Ceiling(entities.Count * InactiveShare);
        foreach (TEntity entity in Shuffle(entities).Take(inactiveCount))
        {
            deactivate(entity);
        }
    }

    private DateTime UpcomingTime(DateTime now)
    {
        return now.Date.AddDays(random.Next(1, 31)).AddHours(random.Next(8, 21));
    }

    private static DateOnly NotOnShabbat(DateOnly date)
    {
        return date.DayOfWeek == DayOfWeek.Saturday ? date.AddDays(-1) : date;
    }

    private string FakeHousePhone(CityInfo city)
    {
        // The "000" exchange marks the number as fake.
        return $"{city.AreaCode}-000{random.Next(0, 10_000):D4}";
    }

    private string FakeCellPhone()
    {
        return $"{Pick(FakeCommunityData.CellPrefixes)}-000{random.Next(0, 10_000):D4}";
    }

    private static string SourceHashOf(Eichud person)
    {
        string source = string.Join('|', person.Tohar, person.FamilyName, person.FirstName, person.Ending, person.FathersName,
            person.Shtibel, person.Street, person.House, person.City, person.ZipCode, person.HousePhone, person.CellPhone, person.Shver);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }

    private Volunteer PickOther(List<Volunteer> volunteers, int excludedCode)
    {
        Volunteer volunteer = Pick(volunteers);
        return volunteer.VolunteerCode == excludedCode ? PickOther(volunteers, excludedCode) : volunteer;
    }

    private bool Chance(double probability)
    {
        return random.NextDouble() < probability;
    }

    private T Pick<T>(IReadOnlyList<T> items)
    {
        return items[random.Next(items.Count)];
    }

    private List<T> Shuffle<T>(IReadOnlyList<T> items)
    {
        T[] shuffled = items.ToArray();
        random.Shuffle(shuffled);
        return shuffled.ToList();
    }
}
