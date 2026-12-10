BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [DeletedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [DeletedByStaffId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [DeletionNote] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [DeletionReason] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [OriginKpiKey] nvarchar(60) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [OriginRowKey] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [Reason] nvarchar(500) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    CREATE TABLE [CampaignAudience] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [Channel] nvarchar(30) NOT NULL,
        [ConsentSnapshotAtUtc] datetime2 NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CampaignAudience] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CampaignAudience_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CampaignAudience_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    CREATE INDEX [IX_Campaigns_DeletedByStaffId] ON [Campaigns] ([DeletedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    CREATE INDEX [IX_Campaigns_DeletionReason_DeletedAtUtc] ON [Campaigns] ([DeletionReason], [DeletedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    CREATE INDEX [IX_CampaignAudience_ContactId] ON [CampaignAudience] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CampaignAudience_Campaign_Contact_Channel] ON [CampaignAudience] ([CampaignId], [ContactId], [Channel]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    ALTER TABLE [Campaigns] ADD CONSTRAINT [FK_Campaigns_Staffs_DeletedByStaffId] FOREIGN KEY ([DeletedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210144257_Phase4CampaignDeletion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210144257_Phase4CampaignDeletion', N'10.0.15');
END;

COMMIT;
GO

