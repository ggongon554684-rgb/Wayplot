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
    VALUES (N'20261211141025_NormalizeMasterSchema', N'10.0.15');
END;

COMMIT;
GO

