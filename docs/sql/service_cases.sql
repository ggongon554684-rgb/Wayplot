BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE TABLE [ServiceCases] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ContactId] uniqueidentifier NULL,
        [OwnerId] uniqueidentifier NULL,
        [LeadId] uniqueidentifier NULL,
        [ParcelId] uniqueidentifier NULL,
        [DealId] uniqueidentifier NULL,
        [Channel] nvarchar(30) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [Summary] nvarchar(200) NOT NULL,
        [Details] nvarchar(2000) NULL,
        [Rating] int NULL,
        [RecordedByStaffId] uniqueidentifier NOT NULL,
        [AssignedToStaffId] uniqueidentifier NULL,
        [SubjectStaffId] uniqueidentifier NULL,
        [ResolutionNote] nvarchar(1000) NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [ResolvedByStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ServiceCases] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ServiceCases_HasParty] CHECK (([ContactId] IS NOT NULL OR [OwnerId] IS NOT NULL)),
        CONSTRAINT [CK_ServiceCases_Rating] CHECK (([Rating] IS NULL OR ([Kind] = N'Feedback' AND [Rating] BETWEEN 1 AND 5))),
        CONSTRAINT [FK_ServiceCases_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Owners_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Owners] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Staffs_AssignedToStaffId] FOREIGN KEY ([AssignedToStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Staffs_RecordedByStaffId] FOREIGN KEY ([RecordedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Staffs_ResolvedByStaffId] FOREIGN KEY ([ResolvedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceCases_Staffs_SubjectStaffId] FOREIGN KEY ([SubjectStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_AssignedToStaffId] ON [ServiceCases] ([AssignedToStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_ContactId] ON [ServiceCases] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_DealId] ON [ServiceCases] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_LeadId] ON [ServiceCases] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_OwnerId] ON [ServiceCases] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_ParcelId] ON [ServiceCases] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_RecordedByStaffId] ON [ServiceCases] ([RecordedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_ResolvedByStaffId] ON [ServiceCases] ([ResolvedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_Status] ON [ServiceCases] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_SubjectStaffId] ON [ServiceCases] ([SubjectStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201123432_AddServiceCases'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201123432_AddServiceCases', N'10.0.15');
END;

COMMIT;
GO

