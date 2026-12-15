BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [BaselineMeasure] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [BaselineSnapshot] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [GoalMetric] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [GoalTarget] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [GoalWindowDays] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [MetricsSnapshotAtDelete] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [CampaignAudience] ADD [ConsentEmailAtSelection] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [CampaignAudience] ADD [ConsentSmsAtSelection] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [CampaignAudience] ADD [ExcludedReason] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    ALTER TABLE [CampaignAudience] ADD [SelectedAtUtc] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    UPDATE [CampaignAudience] SET [SelectedAtUtc] = ISNULL(NULLIF([ConsentSnapshotAtUtc], '0001-01-01T00:00:00'), SYSUTCDATETIME()), [ConsentSmsAtSelection] = CASE WHEN [Channel] = N'Sms' THEN 1 ELSE 0 END, [ConsentEmailAtSelection] = CASE WHEN [Channel] = N'Email' THEN 1 ELSE 0 END WHERE [SelectedAtUtc] < '2000-01-01T00:00:00';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    WITH duplicates AS ( SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [CampaignId], [ContactId] ORDER BY [UpdatedAtUtc] DESC, [Id] DESC) AS rn FROM [CampaignAudience] WHERE [IsDeleted] = 0) UPDATE a SET a.[IsDeleted] = 1, a.[UpdatedAtUtc] = SYSUTCDATETIME() FROM [CampaignAudience] a JOIN duplicates d ON d.[Id] = a.[Id] WHERE d.rn > 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    CREATE INDEX [IX_Campaigns_GoalMetric_MarkedSentAtUtc] ON [Campaigns] ([GoalMetric], [MarkedSentAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CampaignAudience_Campaign_Contact] ON [CampaignAudience] ([CampaignId], [ContactId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211034814_CampaignRedesign'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211034814_CampaignRedesign', N'10.0.15');
END;

COMMIT;
GO

