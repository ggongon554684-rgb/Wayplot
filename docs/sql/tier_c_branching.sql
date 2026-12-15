BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211150109_AddBranchCommissionSplits'
)
BEGIN
    CREATE TABLE [BranchCommissionSplits] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [CompanyPercent] decimal(5,2) NOT NULL,
        [BranchPercent] decimal(5,2) NOT NULL,
        [AgentPercent] decimal(5,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_BranchCommissionSplits] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BranchCommissionSplits_PercentRange] CHECK ([CompanyPercent] >= 0 AND [CompanyPercent] <= 100 AND [BranchPercent] >= 0 AND [BranchPercent] <= 100 AND [AgentPercent] >= 0 AND [AgentPercent] <= 100),
        CONSTRAINT [CK_BranchCommissionSplits_Total] CHECK ([CompanyPercent] + [BranchPercent] + [AgentPercent] = 100),
        CONSTRAINT [FK_BranchCommissionSplits_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211150109_AddBranchCommissionSplits'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_BranchCommissionSplits_BranchId] ON [BranchCommissionSplits] ([BranchId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211150109_AddBranchCommissionSplits'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211150109_AddBranchCommissionSplits', N'10.0.15');
END;

COMMIT;
GO

