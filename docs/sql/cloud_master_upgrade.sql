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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [Plans] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [Tier] nvarchar(10) NOT NULL,
        [MonthlyPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Plans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [Tenants] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ServerName] nvarchar(200) NOT NULL,
        [DatabaseName] nvarchar(128) NOT NULL,
        [SchemaVersion] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Tenants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tenants_Plans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [Plans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [DisplayName] nvarchar(120) NOT NULL,
        [IsActive] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUsers_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [Subscriptions] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [StartsAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [PaymentReference] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Subscriptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Subscriptions_Plans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [Plans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Subscriptions_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_TenantId] ON [AspNetUsers] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_Subscriptions_PlanId] ON [Subscriptions] ([PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_Subscriptions_TenantId] ON [Subscriptions] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tenants_DatabaseName] ON [Tenants] ([DatabaseName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    CREATE INDEX [IX_Tenants_PlanId] ON [Tenants] ([PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101907_Init_Master'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116101907_Init_Master', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    ALTER TABLE [Subscriptions] ADD [SuspendedReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE TABLE [TenantRegistrations] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessName] nvarchar(120) NOT NULL,
        [ContactName] nvarchar(120) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [PaymentReference] nvarchar(100) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ReviewedByUserId] uniqueidentifier NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [RejectionReason] nvarchar(500) NULL,
        [TenantId] uniqueidentifier NULL,
        [ProvisioningNote] nvarchar(500) NULL,
        CONSTRAINT [PK_TenantRegistrations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TenantRegistrations_Plans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [Plans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TenantRegistrations_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Subscriptions_OneActivePerTenant] ON [Subscriptions] ([TenantId]) WHERE [Status] = N''Active''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Plans_Name] ON [Plans] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_Email] ON [TenantRegistrations] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_PlanId] ON [TenantRegistrations] ([PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_Status_SubmittedAtUtc] ON [TenantRegistrations] ([Status], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_TenantId] ON [TenantRegistrations] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211063649_AddTenantRegistrations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211063649_AddTenantRegistrations', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    EXEC sp_executesql N'-- Backfill a Subscription row for any Active/Suspended tenant that lacks one.
    INSERT INTO [Subscriptions] ([Id], [TenantId], [PlanId], [Status], [StartsAtUtc], [ExpiresAtUtc], [PaymentReference], [SuspendedReason])
    SELECT
        NEWID(),
        t.[Id],
        t.[PlanId],
        CASE WHEN t.[Status] = N''Suspended'' THEN N''Suspended'' ELSE N''Active'' END,
        t.[CreatedAtUtc],
        ISNULL(t.[ExpiresAtUtc], DATEADD(YEAR, 1, t.[CreatedAtUtc])),
        N''MIGRATED'',
        CASE WHEN t.[Status] = N''Suspended'' THEN N''Migrated from tenant suspension.'' ELSE NULL END
    FROM [Tenants] t
    WHERE t.[Status] IN (N''Active'', N''Suspended'')
      AND NOT EXISTS (
          SELECT 1 FROM [Subscriptions] s WHERE s.[TenantId] = t.[Id]
      );

    -- Move tenant-level Suspended state onto the tenant''s latest non-replaced subscription.
    WITH latest_sub AS (
        SELECT
            s.[Id],
            s.[TenantId],
            ROW_NUMBER() OVER (
                PARTITION BY s.[TenantId]
                ORDER BY CASE WHEN s.[Status] = N''Replaced'' THEN 1 ELSE 0 END, s.[StartsAtUtc] DESC, s.[Id] DESC
            ) AS rn
        FROM [Subscriptions] s
    )
    UPDATE s
    SET s.[Status] = N''Suspended'',
        s.[SuspendedReason] = ISNULL(NULLIF(LTRIM(RTRIM(s.[SuspendedReason])), N''''), N''Migrated from tenant suspension.'')
    FROM [Subscriptions] s
    INNER JOIN latest_sub ls ON ls.[Id] = s.[Id] AND ls.rn = 1
    INNER JOIN [Tenants] t ON t.[Id] = s.[TenantId]
    WHERE t.[Status] = N''Suspended''
      AND s.[Status] <> N''Suspended'';

    -- Tenant.Status now records workspace provisioning lifecycle only; suspended tenants keep Active databases.
    UPDATE [Tenants]
    SET [Status] = N''Active''
    WHERE [Status] = N''Suspended'';

    -- Phase 2: Preflight integrity before adding M-02 FK and filtered unique indexes on TenantRegistrations.
    UPDATE [TenantRegistrations]
    SET [Email] = LOWER(LTRIM(RTRIM([Email])))
    WHERE [Status] = N''Pending'';

    -- Never hard-delete history: supersede any duplicate Pending registration for the same email.
    WITH duplicate_pending AS (
        SELECT
            [Id],
            ROW_NUMBER() OVER (PARTITION BY [Email] ORDER BY [SubmittedAtUtc] DESC, [Id] DESC) AS rn
        FROM [TenantRegistrations]
        WHERE [Status] = N''Pending''
    )
    UPDATE r
    SET r.[Status] = N''Rejected'',
        r.[RejectionReason] = ISNULL(r.[RejectionReason], N''Superseded by newer pending registration during 3NF migration.''),
        r.[ReviewedAtUtc] = ISNULL(r.[ReviewedAtUtc], SYSUTCDATETIME())
    FROM [TenantRegistrations] r
    INNER JOIN duplicate_pending d ON d.[Id] = r.[Id]
    WHERE d.rn > 1;

    -- Ensure at most one registration references each TenantId before creating UX_TenantRegistrations_TenantId.
    WITH duplicate_tenant AS (
        SELECT
            [Id],
            ROW_NUMBER() OVER (
                PARTITION BY [TenantId]
                ORDER BY CASE WHEN [Status] = N''Approved'' THEN 0 ELSE 1 END, [SubmittedAtUtc] DESC, [Id] DESC
            ) AS rn
        FROM [TenantRegistrations]
        WHERE [TenantId] IS NOT NULL
    )
    UPDATE r
    SET r.[TenantId] = NULL
    FROM [TenantRegistrations] r
    INNER JOIN duplicate_tenant d ON d.[Id] = r.[Id]
    WHERE d.rn > 1;

    -- Clear any dangling ReviewedByUserId that does not point to an existing AspNetUsers row.
    UPDATE r
    SET r.[ReviewedByUserId] = NULL
    FROM [TenantRegistrations] r
    WHERE r.[ReviewedByUserId] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [AspNetUsers] u WHERE u.[Id] = r.[ReviewedByUserId]);';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    ALTER TABLE [Tenants] DROP CONSTRAINT [FK_Tenants_Plans_PlanId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    DROP INDEX [IX_Tenants_PlanId] ON [Tenants];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    DROP INDEX [IX_TenantRegistrations_TenantId] ON [TenantRegistrations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Tenants]') AND [c].[name] = N'ExpiresAtUtc');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Tenants] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Tenants] DROP COLUMN [ExpiresAtUtc];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Tenants]') AND [c].[name] = N'PlanId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Tenants] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Tenants] DROP COLUMN [PlanId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'BranchId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [AspNetUsers] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_ReviewedByUserId] ON [TenantRegistrations] ([ReviewedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TenantRegistrations_PendingEmail] ON [TenantRegistrations] ([Email]) WHERE [Status] = N''Pending''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TenantRegistrations_TenantId] ON [TenantRegistrations] ([TenantId]) WHERE [TenantId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    ALTER TABLE [TenantRegistrations] ADD CONSTRAINT [FK_TenantRegistrations_AspNetUsers_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211141025_NormalizeMasterSchema', N'10.0.16');
END;

COMMIT;
GO

