using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dal.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Eichud",
                columns: table => new
                {
                    EichudCode = table.Column<int>(type: "int", nullable: false),
                    Tohar = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FamilyName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Ending = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FathersName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Shtibel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Street = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    House = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ZipCode = table.Column<int>(type: "int", nullable: true),
                    HousePhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CellPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Shver = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    SourceUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActiveInSource = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SourceHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Eichud__22A0751692FF82C5", x => x.EichudCode);
                });

            migrationBuilder.CreateTable(
                name: "EichudSyncRuns",
                columns: table => new
                {
                    EichudSyncRunCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AddedCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedCount = table.Column<int>(type: "int", nullable: false),
                    RemovedCount = table.Column<int>(type: "int", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EichudSyncRuns", x => x.EichudSyncRunCode);
                });

            migrationBuilder.CreateTable(
                name: "Positions",
                columns: table => new
                {
                    PositionCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Position__83745B0338CA6DCA", x => x.PositionCode);
                });

            migrationBuilder.CreateTable(
                name: "Volunteers",
                columns: table => new
                {
                    VolunteerCode = table.Column<int>(type: "int", nullable: false),
                    PositionCode = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Voluntee__249FDF5695D33AC0", x => x.VolunteerCode);
                    table.ForeignKey(
                        name: "FK__Volunteer__Posit__45F365D3",
                        column: x => x.PositionCode,
                        principalTable: "Positions",
                        principalColumn: "PositionCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__Volun__68487DD7",
                        column: x => x.VolunteerCode,
                        principalTable: "Eichud",
                        principalColumn: "EichudCode");
                });

            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    ProjectCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectName = table.Column<string>(type: "nvarchar(35)", maxLength: 35, nullable: false),
                    ProjectManagerCode = table.Column<int>(type: "int", nullable: true),
                    DomainCode = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Projects__2F3A4949DE7E676F", x => x.ProjectCode);
                    table.ForeignKey(
                        name: "FK__Projects__Domain__37A5467C",
                        column: x => x.DomainCode,
                        principalTable: "Projects",
                        principalColumn: "ProjectCode");
                    table.ForeignKey(
                        name: "FK__Projects__Projec__6754599E",
                        column: x => x.ProjectManagerCode,
                        principalTable: "Volunteers",
                        principalColumn: "VolunteerCode");
                });

            migrationBuilder.CreateTable(
                name: "SubProjects",
                columns: table => new
                {
                    SubProjectCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectCode = table.Column<int>(type: "int", nullable: false),
                    SubProjectName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EstimatedTime = table.Column<double>(type: "float", nullable: true),
                    EstimatedCost = table.Column<double>(type: "float", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__tmp_ms_x__49AE8E1C27D15DA7", x => x.SubProjectCode);
                    table.ForeignKey(
                        name: "FK__SubProjec__Proje__619B8048",
                        column: x => x.ProjectCode,
                        principalTable: "Projects",
                        principalColumn: "ProjectCode");
                });

            migrationBuilder.CreateTable(
                name: "VolunteerDomains",
                columns: table => new
                {
                    VolunteerDomainsCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VolunteerCode = table.Column<int>(type: "int", nullable: false),
                    ProjectCode = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Voluntee__580D6AD82A08ACE1", x => x.VolunteerDomainsCode);
                    table.ForeignKey(
                        name: "FK__Volunteer__Proje__47DBAE45",
                        column: x => x.ProjectCode,
                        principalTable: "Projects",
                        principalColumn: "ProjectCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__Volun__46E78A0C",
                        column: x => x.VolunteerCode,
                        principalTable: "Volunteers",
                        principalColumn: "VolunteerCode");
                });

            migrationBuilder.CreateTable(
                name: "Volunteerings",
                columns: table => new
                {
                    VolunteeringCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DateOfVolunteering = table.Column<DateOnly>(type: "date", nullable: false),
                    VolunteerCode = table.Column<int>(type: "int", nullable: true),
                    PoorManCode = table.Column<int>(type: "int", nullable: true),
                    matcherCode = table.Column<int>(type: "int", nullable: true),
                    ProjectCode = table.Column<int>(type: "int", nullable: true),
                    SubProjectCode = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__tmp_ms_x__14E272E0721B3015", x => x.VolunteeringCode);
                    table.ForeignKey(
                        name: "FK__Volunteer__PoorM__6383C8BA",
                        column: x => x.PoorManCode,
                        principalTable: "Eichud",
                        principalColumn: "EichudCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__Proje__656C112C",
                        column: x => x.ProjectCode,
                        principalTable: "Projects",
                        principalColumn: "ProjectCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__SubPr__66603565",
                        column: x => x.SubProjectCode,
                        principalTable: "SubProjects",
                        principalColumn: "SubProjectCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__Volun__628FA481",
                        column: x => x.VolunteerCode,
                        principalTable: "Volunteers",
                        principalColumn: "VolunteerCode");
                    table.ForeignKey(
                        name: "FK__Volunteer__match__6477ECF3",
                        column: x => x.matcherCode,
                        principalTable: "Volunteers",
                        principalColumn: "VolunteerCode");
                });

            migrationBuilder.CreateTable(
                name: "VolunteeringTasks",
                columns: table => new
                {
                    TaskCode = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubProjectCode = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ScheduledAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FromLocation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ToLocation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PoorManCode = table.Column<int>(type: "int", nullable: true),
                    AssignedVolunteerCode = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VolunteeringCode = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolunteeringTasks", x => x.TaskCode);
                    table.CheckConstraint("CK_VolunteeringTasks_Status", "[Status] IN ('Open', 'Assigned', 'Done', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_VolunteeringTasks_Eichud_PoorManCode",
                        column: x => x.PoorManCode,
                        principalTable: "Eichud",
                        principalColumn: "EichudCode",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VolunteeringTasks_SubProjects_SubProjectCode",
                        column: x => x.SubProjectCode,
                        principalTable: "SubProjects",
                        principalColumn: "SubProjectCode",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VolunteeringTasks_Volunteerings_VolunteeringCode",
                        column: x => x.VolunteeringCode,
                        principalTable: "Volunteerings",
                        principalColumn: "VolunteeringCode",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VolunteeringTasks_Volunteers_AssignedVolunteerCode",
                        column: x => x.AssignedVolunteerCode,
                        principalTable: "Volunteers",
                        principalColumn: "VolunteerCode",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Eichud_FamilyName_FirstName",
                table: "Eichud",
                columns: new[] { "FamilyName", "FirstName" });

            migrationBuilder.CreateIndex(
                name: "IX_Projects_DomainCode",
                table: "Projects",
                column: "DomainCode");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_ProjectManagerCode",
                table: "Projects",
                column: "ProjectManagerCode");

            migrationBuilder.CreateIndex(
                name: "IX_SubProjects_ProjectCode",
                table: "SubProjects",
                column: "ProjectCode");

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerDomains_ProjectCode",
                table: "VolunteerDomains",
                column: "ProjectCode");

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerDomains_VolunteerCode_ProjectCode",
                table: "VolunteerDomains",
                columns: new[] { "VolunteerCode", "ProjectCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_DateOfVolunteering",
                table: "Volunteerings",
                column: "DateOfVolunteering",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_MatcherCode",
                table: "Volunteerings",
                columns: new[] { "matcherCode", "DateOfVolunteering" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_PoorManCode",
                table: "Volunteerings",
                column: "PoorManCode");

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_ProjectCode_DateOfVolunteering",
                table: "Volunteerings",
                columns: new[] { "ProjectCode", "DateOfVolunteering" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_SubProjectCode",
                table: "Volunteerings",
                columns: new[] { "SubProjectCode", "DateOfVolunteering" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Volunteerings_VolunteerCode_DateOfVolunteering",
                table: "Volunteerings",
                columns: new[] { "VolunteerCode", "DateOfVolunteering" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_VolunteeringTasks_AssignedVolunteerCode_Status_ScheduledAt",
                table: "VolunteeringTasks",
                columns: new[] { "AssignedVolunteerCode", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VolunteeringTasks_PoorManCode",
                table: "VolunteeringTasks",
                column: "PoorManCode");

            migrationBuilder.CreateIndex(
                name: "IX_VolunteeringTasks_SubProjectCode_Status_ScheduledAt",
                table: "VolunteeringTasks",
                columns: new[] { "SubProjectCode", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VolunteeringTasks_VolunteeringCode",
                table: "VolunteeringTasks",
                column: "VolunteeringCode");

            migrationBuilder.CreateIndex(
                name: "IX_Volunteers_PositionCode",
                table: "Volunteers",
                column: "PositionCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EichudSyncRuns");

            migrationBuilder.DropTable(
                name: "VolunteerDomains");

            migrationBuilder.DropTable(
                name: "VolunteeringTasks");

            migrationBuilder.DropTable(
                name: "Volunteerings");

            migrationBuilder.DropTable(
                name: "SubProjects");

            migrationBuilder.DropTable(
                name: "Projects");

            migrationBuilder.DropTable(
                name: "Volunteers");

            migrationBuilder.DropTable(
                name: "Positions");

            migrationBuilder.DropTable(
                name: "Eichud");
        }
    }
}
