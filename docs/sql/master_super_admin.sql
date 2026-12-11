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
    VALUES (N'20261211063649_AddTenantRegistrations', N'10.0.15');
END;

COMMIT;
GO

