using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace Dal.Models;

public partial class DbManager : DbContext
{
    public DbManager(DbContextOptions<DbManager> options)
        : base(options)
    {
    }

    public virtual DbSet<Eichud> Eichuds { get; set; }

    public virtual DbSet<Position> Positions { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<SubProject> SubProjects { get; set; }

    public virtual DbSet<Volunteer> Volunteers { get; set; }

    public virtual DbSet<VolunteerDomain> VolunteerDomains { get; set; }

    public virtual DbSet<Volunteering> Volunteerings { get; set; }

    public virtual DbSet<VolunteeringTask> VolunteeringTasks { get; set; }

    public virtual DbSet<EichudSyncRun> EichudSyncRuns { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Eichud is a local copy of an external registry. Text columns are variable-length Unicode,
        // with room above the old fixed lengths, and have no database defaults: a missing value stays NULL.
        modelBuilder.Entity<Eichud>(entity =>
        {
            entity.HasKey(e => e.EichudCode).HasName("PK__Eichud__22A0751692FF82C5");

            entity.ToTable("Eichud");

            entity.Property(e => e.EichudCode).ValueGeneratedNever();
            entity.Property(e => e.CellPhone).HasMaxLength(30);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.Ending).HasMaxLength(30);
            entity.Property(e => e.FamilyName).HasMaxLength(50);
            entity.Property(e => e.FathersName).HasMaxLength(50);
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.House).HasMaxLength(20);
            entity.Property(e => e.HousePhone).HasMaxLength(30);
            entity.Property(e => e.Shtibel).HasMaxLength(50);
            entity.Property(e => e.Shver).HasMaxLength(80);
            entity.Property(e => e.Street).HasMaxLength(50);
            entity.Property(e => e.Tohar).HasMaxLength(30);
            entity.Property(e => e.SourceHash).HasMaxLength(64);
            entity.Property(e => e.IsActiveInSource).HasDefaultValue(true);

            // Default order of GET /api/Eichud and GET /api/Volunteer (sort=name).
            entity.HasIndex(e => new { e.FamilyName, e.FirstName }).HasDatabaseName("IX_Eichud_FamilyName_FirstName");
        });

        modelBuilder.Entity<EichudSyncRun>(entity =>
        {
            entity.HasKey(e => e.EichudSyncRunCode);
            entity.Property(e => e.Error).HasMaxLength(2000);
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.HasKey(e => e.PositionCode).HasName("PK__Position__83745B0338CA6DCA");

            // The C# properties are PascalCase; the column names stay pinned to the existing schema.
            entity.Property(e => e.PositionCode).HasColumnName("PositionCode");
            entity.Property(e => e.PositionName)
                .HasMaxLength(50)
                .HasColumnName("PositionName");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.ProjectCode).HasName("PK__Projects__2F3A4949DE7E676F");

            entity.Property(e => e.ProjectName).HasMaxLength(35);
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.DomainCodeNavigation).WithMany(p => p.InverseDomainCodeNavigation)
                .HasForeignKey(d => d.DomainCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Projects__Domain__37A5467C");

            entity.HasOne(d => d.ProjectManagerCodeNavigation).WithMany(p => p.Projects)
                .HasForeignKey(d => d.ProjectManagerCode)
                .HasConstraintName("FK__Projects__Projec__6754599E");
        });

        modelBuilder.Entity<SubProject>(entity =>
        {
            entity.HasKey(e => e.SubProjectCode).HasName("PK__tmp_ms_x__49AE8E1C27D15DA7");

            entity.Property(e => e.SubProjectName).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.ProjectCodeNavigation).WithMany(p => p.SubProjects)
                .HasForeignKey(d => d.ProjectCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__SubProjec__Proje__619B8048");
        });

        modelBuilder.Entity<Volunteer>(entity =>
        {
            entity.HasKey(e => e.VolunteerCode).HasName("PK__Voluntee__249FDF5695D33AC0");

            entity.Property(e => e.VolunteerCode).ValueGeneratedNever();
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.PositionCodeNavigation).WithMany(p => p.Volunteers)
                .HasForeignKey(d => d.PositionCode)
                .HasConstraintName("FK__Volunteer__Posit__45F365D3");

            entity.HasOne(d => d.VolunteerCodeNavigation).WithOne(p => p.Volunteer)
                .HasForeignKey<Volunteer>(d => d.VolunteerCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Volunteer__Volun__68487DD7");
        });

        modelBuilder.Entity<VolunteerDomain>(entity =>
        {
            // The project codes of each volunteer on a list page, and PUT /api/Volunteer/domains; unique blocks duplicate pairs.
            entity.HasIndex(v => new { v.VolunteerCode, v.ProjectCode })
         .IsUnique();
            entity.HasKey(e => e.VolunteerDomainsCode).HasName("PK__Voluntee__580D6AD82A08ACE1");

            entity.Property(e => e.VolunteerDomainsCode).ValueGeneratedOnAdd();

            entity.HasOne(d => d.ProjectCodeNavigation).WithMany(p => p.VolunteerDomains)
                .HasForeignKey(d => d.ProjectCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Volunteer__Proje__47DBAE45");

            entity.HasOne(d => d.VolunteerCodeNavigation).WithMany(p => p.VolunteerDomains)
                .HasForeignKey(d => d.VolunteerCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Volunteer__Volun__46E78A0C");
        });

        modelBuilder.Entity<Volunteering>(entity =>
        {
            entity.HasKey(e => e.VolunteeringCode).HasName("PK__tmp_ms_x__14E272E0721B3015");

            entity.Property(e => e.MatcherCode).HasColumnName("matcherCode");

            // Indexes for the paged list, its filters and the statistics: equality on the first column, date order on the second.
            // The clustered key VolunteeringCode is part of every nonclustered index, so it completes the stable sort for free.
            // Default list order (date DESC, code DESC), the from/to filter and grouping by day / month / year.
            entity.HasIndex(e => e.DateOfVolunteering).IsDescending().HasDatabaseName("IX_Volunteerings_DateOfVolunteering");
            // List filtered by volunteer in date order; grouping by volunteer (the ranking).
            entity.HasIndex(e => new { e.VolunteerCode, e.DateOfVolunteering }).IsDescending(false, true)
                .HasDatabaseName("IX_Volunteerings_VolunteerCode_DateOfVolunteering");
            // List filtered by project in date order; grouping by project.
            entity.HasIndex(e => new { e.ProjectCode, e.DateOfVolunteering }).IsDescending(false, true)
                .HasDatabaseName("IX_Volunteerings_ProjectCode_DateOfVolunteering");
            // Grouping by matcher (the volunteer who arranged the match).
            entity.HasIndex(e => new { e.MatcherCode, e.DateOfVolunteering }).IsDescending(false, true)
                .HasDatabaseName("IX_Volunteerings_MatcherCode");
            // Grouping by sub-project.
            entity.HasIndex(e => new { e.SubProjectCode, e.DateOfVolunteering }).IsDescending(false, true)
                .HasDatabaseName("IX_Volunteerings_SubProjectCode");

            entity.HasOne(d => d.MatcherCodeNavigation).WithMany(p => p.VolunteeringMatcherCodeNavigations)
                .HasForeignKey(d => d.MatcherCode)
                .HasConstraintName("FK__Volunteer__match__6477ECF3");

            entity.HasOne(d => d.PoorManCodeNavigation).WithMany(p => p.Volunteerings)
                .HasForeignKey(d => d.PoorManCode)
                .HasConstraintName("FK__Volunteer__PoorM__6383C8BA");

            entity.HasOne(d => d.ProjectCodeNavigation).WithMany(p => p.Volunteerings)
                .HasForeignKey(d => d.ProjectCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Volunteer__Proje__656C112C");

            entity.HasOne(d => d.SubProjectCodeNavigation).WithMany(p => p.Volunteerings)
                .HasForeignKey(d => d.SubProjectCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Volunteer__SubPr__66603565");

            entity.HasOne(d => d.VolunteerCodeNavigation).WithMany(p => p.VolunteeringVolunteerCodeNavigations)
                .HasForeignKey(d => d.VolunteerCode)
                .HasConstraintName("FK__Volunteer__Volun__628FA481");
        });

        modelBuilder.Entity<VolunteeringTask>(entity =>
        {
            entity.HasKey(e => e.TaskCode);

            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.FromLocation).HasMaxLength(200);
            entity.Property(e => e.ToLocation).HasMaxLength(200);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(VolunteeringTaskStatus.Open);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_VolunteeringTasks_Status",
                "[Status] IN ('Open', 'Assigned', 'Done', 'Cancelled')"));

            // The board of one activity type: open and assigned tasks in time order.
            entity.HasIndex(e => new { e.SubProjectCode, e.Status, e.ScheduledAt })
                .HasDatabaseName("IX_VolunteeringTasks_SubProjectCode_Status_ScheduledAt");
            // The pending work of one volunteer.
            entity.HasIndex(e => new { e.AssignedVolunteerCode, e.Status, e.ScheduledAt })
                .HasDatabaseName("IX_VolunteeringTasks_AssignedVolunteerCode_Status_ScheduledAt");

            // No cascades: a task is never removed by deleting something it points to.
            entity.HasOne(d => d.SubProjectCodeNavigation).WithMany()
                .HasForeignKey(d => d.SubProjectCode)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(d => d.PoorManCodeNavigation).WithMany()
                .HasForeignKey(d => d.PoorManCode)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(d => d.AssignedVolunteerCodeNavigation).WithMany()
                .HasForeignKey(d => d.AssignedVolunteerCode)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(d => d.VolunteeringCodeNavigation).WithMany()
                .HasForeignKey(d => d.VolunteeringCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        OnModelCreatingPartial(modelBuilder);
    }


    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
