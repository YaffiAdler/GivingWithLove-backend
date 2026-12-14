IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [Eichud] (
        [EichudCode] int NOT NULL,
        [Tohar] nvarchar(30) NULL,
        [FamilyName] nvarchar(50) NULL,
        [FirstName] nvarchar(50) NULL,
        [Ending] nvarchar(30) NULL,
        [FathersName] nvarchar(50) NULL,
        [Shtibel] nvarchar(50) NULL,
        [Street] nvarchar(50) NULL,
        [House] nvarchar(20) NULL,
        [City] nvarchar(50) NULL,
        [ZipCode] int NULL,
        [HousePhone] nvarchar(30) NULL,
        [CellPhone] nvarchar(30) NULL,
        [Shver] nvarchar(80) NULL,
        [SourceUpdatedAt] datetime2 NULL,
        [IsActiveInSource] bit NOT NULL DEFAULT CAST(1 AS bit),
        [SourceHash] nvarchar(64) NULL,
        CONSTRAINT [PK__Eichud__22A0751692FF82C5] PRIMARY KEY ([EichudCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [EichudSyncRuns] (
        [EichudSyncRunCode] int NOT NULL IDENTITY,
        [StartedAt] datetime2 NOT NULL,
        [FinishedAt] datetime2 NULL,
        [AddedCount] int NOT NULL,
        [UpdatedCount] int NOT NULL,
        [RemovedCount] int NOT NULL,
        [Error] nvarchar(2000) NULL,
        CONSTRAINT [PK_EichudSyncRuns] PRIMARY KEY ([EichudSyncRunCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [Positions] (
        [PositionCode] int NOT NULL IDENTITY,
        [PositionName] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK__Position__83745B0338CA6DCA] PRIMARY KEY ([PositionCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [Volunteers] (
        [VolunteerCode] int NOT NULL,
        [PositionCode] int NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK__Voluntee__249FDF5695D33AC0] PRIMARY KEY ([VolunteerCode]),
        CONSTRAINT [FK__Volunteer__Posit__45F365D3] FOREIGN KEY ([PositionCode]) REFERENCES [Positions] ([PositionCode]),
        CONSTRAINT [FK__Volunteer__Volun__68487DD7] FOREIGN KEY ([VolunteerCode]) REFERENCES [Eichud] ([EichudCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [Projects] (
        [ProjectCode] int NOT NULL IDENTITY,
        [ProjectName] nvarchar(35) NOT NULL,
        [ProjectManagerCode] int NULL,
        [DomainCode] int NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK__Projects__2F3A4949DE7E676F] PRIMARY KEY ([ProjectCode]),
        CONSTRAINT [FK__Projects__Domain__37A5467C] FOREIGN KEY ([DomainCode]) REFERENCES [Projects] ([ProjectCode]),
        CONSTRAINT [FK__Projects__Projec__6754599E] FOREIGN KEY ([ProjectManagerCode]) REFERENCES [Volunteers] ([VolunteerCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [SubProjects] (
        [SubProjectCode] int NOT NULL IDENTITY,
        [ProjectCode] int NOT NULL,
        [SubProjectName] nvarchar(50) NOT NULL,
        [EstimatedTime] float NULL,
        [EstimatedCost] float NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK__tmp_ms_x__49AE8E1C27D15DA7] PRIMARY KEY ([SubProjectCode]),
        CONSTRAINT [FK__SubProjec__Proje__619B8048] FOREIGN KEY ([ProjectCode]) REFERENCES [Projects] ([ProjectCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [VolunteerDomains] (
        [VolunteerDomainsCode] int NOT NULL IDENTITY,
        [VolunteerCode] int NOT NULL,
        [ProjectCode] int NOT NULL,
        CONSTRAINT [PK__Voluntee__580D6AD82A08ACE1] PRIMARY KEY ([VolunteerDomainsCode]),
        CONSTRAINT [FK__Volunteer__Proje__47DBAE45] FOREIGN KEY ([ProjectCode]) REFERENCES [Projects] ([ProjectCode]),
        CONSTRAINT [FK__Volunteer__Volun__46E78A0C] FOREIGN KEY ([VolunteerCode]) REFERENCES [Volunteers] ([VolunteerCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [Volunteerings] (
        [VolunteeringCode] int NOT NULL IDENTITY,
        [DateOfVolunteering] date NOT NULL,
        [VolunteerCode] int NULL,
        [PoorManCode] int NULL,
        [matcherCode] int NULL,
        [ProjectCode] int NULL,
        [SubProjectCode] int NULL,
        CONSTRAINT [PK__tmp_ms_x__14E272E0721B3015] PRIMARY KEY ([VolunteeringCode]),
        CONSTRAINT [FK__Volunteer__PoorM__6383C8BA] FOREIGN KEY ([PoorManCode]) REFERENCES [Eichud] ([EichudCode]),
        CONSTRAINT [FK__Volunteer__Proje__656C112C] FOREIGN KEY ([ProjectCode]) REFERENCES [Projects] ([ProjectCode]),
        CONSTRAINT [FK__Volunteer__SubPr__66603565] FOREIGN KEY ([SubProjectCode]) REFERENCES [SubProjects] ([SubProjectCode]),
        CONSTRAINT [FK__Volunteer__Volun__628FA481] FOREIGN KEY ([VolunteerCode]) REFERENCES [Volunteers] ([VolunteerCode]),
        CONSTRAINT [FK__Volunteer__match__6477ECF3] FOREIGN KEY ([matcherCode]) REFERENCES [Volunteers] ([VolunteerCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE TABLE [VolunteeringTasks] (
        [TaskCode] int NOT NULL IDENTITY,
        [SubProjectCode] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [ScheduledAt] datetime2 NOT NULL,
        [FromLocation] nvarchar(200) NULL,
        [ToLocation] nvarchar(200) NULL,
        [PoorManCode] int NULL,
        [AssignedVolunteerCode] int NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Open',
        [CreatedBy] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [VolunteeringCode] int NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_VolunteeringTasks] PRIMARY KEY ([TaskCode]),
        CONSTRAINT [CK_VolunteeringTasks_Status] CHECK ([Status] IN ('Open', 'Assigned', 'Done', 'Cancelled')),
        CONSTRAINT [FK_VolunteeringTasks_Eichud_PoorManCode] FOREIGN KEY ([PoorManCode]) REFERENCES [Eichud] ([EichudCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VolunteeringTasks_SubProjects_SubProjectCode] FOREIGN KEY ([SubProjectCode]) REFERENCES [SubProjects] ([SubProjectCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VolunteeringTasks_Volunteerings_VolunteeringCode] FOREIGN KEY ([VolunteeringCode]) REFERENCES [Volunteerings] ([VolunteeringCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VolunteeringTasks_Volunteers_AssignedVolunteerCode] FOREIGN KEY ([AssignedVolunteerCode]) REFERENCES [Volunteers] ([VolunteerCode]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Eichud_FamilyName_FirstName] ON [Eichud] ([FamilyName], [FirstName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Projects_DomainCode] ON [Projects] ([DomainCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Projects_ProjectManagerCode] ON [Projects] ([ProjectManagerCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SubProjects_ProjectCode] ON [SubProjects] ([ProjectCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VolunteerDomains_ProjectCode] ON [VolunteerDomains] ([ProjectCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_VolunteerDomains_VolunteerCode_ProjectCode] ON [VolunteerDomains] ([VolunteerCode], [ProjectCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_DateOfVolunteering] ON [Volunteerings] ([DateOfVolunteering] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_MatcherCode] ON [Volunteerings] ([matcherCode], [DateOfVolunteering] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_PoorManCode] ON [Volunteerings] ([PoorManCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_ProjectCode_DateOfVolunteering] ON [Volunteerings] ([ProjectCode], [DateOfVolunteering] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_SubProjectCode] ON [Volunteerings] ([SubProjectCode], [DateOfVolunteering] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteerings_VolunteerCode_DateOfVolunteering] ON [Volunteerings] ([VolunteerCode], [DateOfVolunteering] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VolunteeringTasks_AssignedVolunteerCode_Status_ScheduledAt] ON [VolunteeringTasks] ([AssignedVolunteerCode], [Status], [ScheduledAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VolunteeringTasks_PoorManCode] ON [VolunteeringTasks] ([PoorManCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VolunteeringTasks_SubProjectCode_Status_ScheduledAt] ON [VolunteeringTasks] ([SubProjectCode], [Status], [ScheduledAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VolunteeringTasks_VolunteeringCode] ON [VolunteeringTasks] ([VolunteeringCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Volunteers_PositionCode] ON [Volunteers] ([PositionCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202162735_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202162735_InitialCreate', N'8.0.0');
END;
GO

COMMIT;
GO

