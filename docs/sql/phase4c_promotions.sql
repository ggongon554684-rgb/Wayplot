BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210151558_Phase4cCampaignPromotions'
)
BEGIN
    CREATE TABLE [CampaignPromotions] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [Label] nvarchar(60) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CampaignPromotions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CampaignPromotions_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210151558_Phase4cCampaignPromotions'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CampaignPromotions_Campaign_Label] ON [CampaignPromotions] ([CampaignId], [Label]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210151558_Phase4cCampaignPromotions'
)
BEGIN

    INSERT INTO [CampaignPromotions]
        ([Id], [CampaignId], [Label], [BranchId], [CreatedAtUtc], [CreatedBy],
         [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), [source].[CampaignId], [source].[Label], [source].[BranchId],
           SYSUTCDATETIME(), N'migration', SYSUTCDATETIME(), N'migration', 1, N'Pending', 0
    FROM (
        SELECT DISTINCT
               [c].[Id] AS [CampaignId],
               LEFT(LTRIM(RTRIM([j].[value])), 60) AS [Label],
               [c].[BranchId] AS [BranchId]
        FROM [Campaigns] AS [c]
        CROSS APPLY OPENJSON([c].[PromotionsJson]) AS [j]
        WHERE ISJSON([c].[PromotionsJson]) = 1
          AND LTRIM(RTRIM([j].[value])) <> ''
    ) AS [source];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210151558_Phase4cCampaignPromotions'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Campaigns]') AND [c].[name] = N'PromotionsJson');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Campaigns] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Campaigns] DROP COLUMN [PromotionsJson];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210151558_Phase4cCampaignPromotions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210151558_Phase4cCampaignPromotions', N'10.0.15');
END;

COMMIT;
GO

