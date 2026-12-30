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
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditEntries] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NULL,
        [Action] nvarchar(60) NOT NULL,
        [Detail] nvarchar(300) NOT NULL,
        [IpAddress] nvarchar(64) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditEntries] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [PasswordHash] nvarchar(256) NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [SecurityStamp] nvarchar(64) NOT NULL,
        [FailedLoginCount] int NOT NULL,
        [LockedUntil] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [LastLoginAt] datetime2 NULL,
        [PrivacyAcceptedAt] datetime2 NULL,
        [WorkoutReminders] bit NOT NULL,
        [MealReminders] bit NOT NULL,
        [AppointmentReminders] bit NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [Message] nvarchar(400) NOT NULL,
        [Link] nvarchar(200) NULL,
        [ReminderKey] nvarchar(80) NULL,
        [IsRead] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [TrainerProfiles] (
        [UserId] int NOT NULL,
        [ProfessionalType] nvarchar(30) NOT NULL,
        [Specialisation] nvarchar(120) NOT NULL,
        [Bio] nvarchar(600) NULL,
        [YearsOfExperience] int NOT NULL,
        CONSTRAINT [PK_TrainerProfiles] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_TrainerProfiles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [ClientProfiles] (
        [UserId] int NOT NULL,
        [DateOfBirth] datetime2 NOT NULL,
        [Gender] nvarchar(30) NOT NULL,
        [HeightCm] decimal(6,2) NOT NULL,
        [TargetWeightKg] decimal(6,2) NULL,
        [Goal] nvarchar(30) NOT NULL,
        [MedicalNotes] nvarchar(max) NULL,
        [TrainerId] int NULL,
        CONSTRAINT [PK_ClientProfiles] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_ClientProfiles_TrainerProfiles_TrainerId] FOREIGN KEY ([TrainerId]) REFERENCES [TrainerProfiles] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClientProfiles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [ProfessionalId] int NOT NULL,
        [StartsAt] datetime2 NOT NULL,
        [EndsAt] datetime2 NOT NULL,
        [DurationMinutes] int NOT NULL,
        [Mode] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Reason] nvarchar(max) NOT NULL,
        [ResponseNote] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Appointments_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Appointments_TrainerProfiles_ProfessionalId] FOREIGN KEY ([ProfessionalId]) REFERENCES [TrainerProfiles] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [DietPlans] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [TrainerId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [DailyCalorieTarget] int NOT NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DietPlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DietPlans_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_DietPlans_TrainerProfiles_TrainerId] FOREIGN KEY ([TrainerId]) REFERENCES [TrainerProfiles] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [Feedback] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [TrainerId] int NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Feedback] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Feedback_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Feedback_TrainerProfiles_TrainerId] FOREIGN KEY ([TrainerId]) REFERENCES [TrainerProfiles] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [HealthMetrics] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [Date] datetime2 NOT NULL,
        [WeightKg] decimal(6,2) NOT NULL,
        [RestingHeartRate] int NULL,
        [SystolicPressure] int NULL,
        [DiastolicPressure] int NULL,
        [SleepHours] decimal(6,2) NULL,
        [Notes] nvarchar(max) NULL,
        CONSTRAINT [PK_HealthMetrics] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HealthMetrics_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [MealLogs] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [Date] datetime2 NOT NULL,
        [MealType] nvarchar(30) NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        [Calories] int NOT NULL,
        [ProteinGrams] int NULL,
        [CarbsGrams] int NULL,
        [FatGrams] int NULL,
        CONSTRAINT [PK_MealLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MealLogs_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkoutLogs] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [Date] datetime2 NOT NULL,
        [Activity] nvarchar(100) NOT NULL,
        [Category] nvarchar(30) NOT NULL,
        [Intensity] nvarchar(30) NOT NULL,
        [DurationMinutes] int NOT NULL,
        [CaloriesBurned] int NOT NULL,
        [Notes] nvarchar(300) NULL,
        CONSTRAINT [PK_WorkoutLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkoutLogs_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkoutPlans] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [TrainerId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_WorkoutPlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkoutPlans_ClientProfiles_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [ClientProfiles] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_WorkoutPlans_TrainerProfiles_TrainerId] FOREIGN KEY ([TrainerId]) REFERENCES [TrainerProfiles] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [PlanMeals] (
        [Id] int NOT NULL IDENTITY,
        [DietPlanId] int NOT NULL,
        [MealType] nvarchar(30) NOT NULL,
        [TimeOfDay] time NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        [Calories] int NOT NULL,
        CONSTRAINT [PK_PlanMeals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlanMeals_DietPlans_DietPlanId] FOREIGN KEY ([DietPlanId]) REFERENCES [DietPlans] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE TABLE [PlanExercises] (
        [Id] int NOT NULL IDENTITY,
        [WorkoutPlanId] int NOT NULL,
        [Day] nvarchar(30) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Category] nvarchar(30) NOT NULL,
        [Sets] int NULL,
        [Reps] int NULL,
        [DurationMinutes] int NOT NULL,
        CONSTRAINT [PK_PlanExercises] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlanExercises_WorkoutPlans_WorkoutPlanId] FOREIGN KEY ([WorkoutPlanId]) REFERENCES [WorkoutPlans] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appointments_ClientId] ON [Appointments] ([ClientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appointments_ProfessionalId_StartsAt] ON [Appointments] ([ProfessionalId], [StartsAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_CreatedAt] ON [AuditEntries] ([CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClientProfiles_TrainerId] ON [ClientProfiles] ([TrainerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_DietPlans_ClientId] ON [DietPlans] ([ClientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_DietPlans_TrainerId] ON [DietPlans] ([TrainerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Feedback_ClientId] ON [Feedback] ([ClientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Feedback_TrainerId] ON [Feedback] ([TrainerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HealthMetrics_ClientId_Date] ON [HealthMetrics] ([ClientId], [Date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MealLogs_ClientId_Date] ON [MealLogs] ([ClientId], [Date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Notifications_UserId_ReminderKey] ON [Notifications] ([UserId], [ReminderKey]) WHERE [ReminderKey] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PlanExercises_WorkoutPlanId] ON [PlanExercises] ([WorkoutPlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PlanMeals_DietPlanId] ON [PlanMeals] ([DietPlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkoutLogs_ClientId_Date] ON [WorkoutLogs] ([ClientId], [Date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkoutPlans_ClientId] ON [WorkoutPlans] ([ClientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkoutPlans_TrainerId] ON [WorkoutPlans] ([TrainerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230042035_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230042035_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

