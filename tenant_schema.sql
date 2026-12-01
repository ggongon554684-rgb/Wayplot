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
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Contacts] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(max) NULL,
        [PhoneNormalized] nvarchar(11) NULL,
        [Email] nvarchar(200) NULL,
        [Source] nvarchar(30) NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [ConsentSms] bit NOT NULL,
        [ConsentEmail] bit NOT NULL,
        [ConsentAtUtc] datetime2 NULL,
        [ReferrerContactId] uniqueidentifier NULL,
        [ReferrerStaffId] uniqueidentifier NULL,
        [ReferrerName] nvarchar(max) NULL,
        [ReferrerPhone] nvarchar(max) NULL,
        [AssignedStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Outbox] (
        [Id] uniqueidentifier NOT NULL,
        [ChangeId] uniqueidentifier NOT NULL,
        [TableName] nvarchar(100) NOT NULL,
        [RecordId] uniqueidentifier NOT NULL,
        [Operation] nvarchar(max) NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [Attempts] int NOT NULL,
        CONSTRAINT [PK_Outbox] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Owners] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NULL,
        [ListingAgreementOnFile] bit NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Owners] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Settings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Staffs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Username] nvarchar(100) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Role] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Staffs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Parcels] (
        [Id] uniqueidentifier NOT NULL,
        [Label] nvarchar(60) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [AreaSqm] decimal(18,2) NOT NULL,
        [Zoning] nvarchar(max) NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [ReservationFee] decimal(18,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [GeoJson] nvarchar(max) NULL,
        [Latitude] float NULL,
        [Longitude] float NULL,
        [TaxDeclarationNo] nvarchar(max) NOT NULL,
        [TitleNo] nvarchar(max) NOT NULL,
        [Utilities] nvarchar(max) NOT NULL,
        [RoadAccess] nvarchar(max) NOT NULL,
        [OwnerId] uniqueidentifier NOT NULL,
        [AssignedStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Parcels] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Parcels_Owners_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Owners] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Leads] (
        [Id] uniqueidentifier NOT NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [Stage] nvarchar(30) NOT NULL,
        [CloseRequested] bit NOT NULL,
        [OfferAmount] decimal(18,2) NULL,
        [LostReason] nvarchar(max) NULL,
        [AppointmentAtUtc] datetime2 NULL,
        [LastActivityAtUtc] datetime2 NOT NULL,
        [AssignedStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Leads] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Leads_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Leads_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [ParcelPhotos] (
        [Id] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [FileName] nvarchar(max) NOT NULL,
        [StoragePath] nvarchar(max) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ParcelPhotos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ParcelPhotos_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Deals] (
        [Id] uniqueidentifier NOT NULL,
        [LeadId] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [AgentStaffId] uniqueidentifier NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [Discount] decimal(18,2) NOT NULL,
        [ReservationFee] decimal(18,2) NOT NULL,
        [DownPayment] decimal(18,2) NOT NULL,
        [IsInstallment] bit NOT NULL,
        [InstallmentCount] int NOT NULL,
        [InstallmentAmount] decimal(18,2) NOT NULL,
        [DueDay] int NOT NULL,
        [LatePenaltyPercentPerMonth] decimal(18,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [IsActive] bit NOT NULL,
        [ConfirmedAtUtc] datetime2 NULL,
        [ConfirmedByStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Deals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Deals_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Deals_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Deals_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Interactions] (
        [Id] uniqueidentifier NOT NULL,
        [LeadId] uniqueidentifier NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Channel] nvarchar(30) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [Note] nvarchar(max) NOT NULL,
        [Rating] int NULL,
        [ComplaintStatus] nvarchar(30) NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [LoggedByStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Interactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Interactions_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [StageHistories] (
        [Id] uniqueidentifier NOT NULL,
        [LeadId] uniqueidentifier NOT NULL,
        [FromStage] nvarchar(30) NULL,
        [ToStage] nvarchar(30) NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [ChangedByStaffId] uniqueidentifier NULL,
        [Note] nvarchar(max) NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_StageHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StageHistories_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Commissions] (
        [Id] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NOT NULL,
        [RecipientStaffId] uniqueidentifier NULL,
        [RecipientRole] nvarchar(max) NOT NULL,
        [Rate] decimal(18,2) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [PaidAtUtc] datetime2 NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Commissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Commissions_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Documents] (
        [Id] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NULL,
        [ParcelId] uniqueidentifier NULL,
        [Type] nvarchar(30) NOT NULL,
        [FileName] nvarchar(max) NOT NULL,
        [StoragePath] nvarchar(max) NOT NULL,
        [UploadedByStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Documents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Documents_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Documents_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [LandownerPayouts] (
        [Id] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NOT NULL,
        [OwnerId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaidAtUtc] datetime2 NOT NULL,
        [Reference] nvarchar(max) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_LandownerPayouts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LandownerPayouts_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LandownerPayouts_Owners_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Owners] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NOT NULL,
        [PaidAtUtc] datetime2 NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Method] nvarchar(30) NOT NULL,
        [ReceiptNo] nvarchar(50) NOT NULL,
        [RecordedByStaffId] uniqueidentifier NULL,
        [Status] nvarchar(30) NOT NULL,
        [ReviewNote] nvarchar(max) NULL,
        [ConfirmedAtUtc] datetime2 NULL,
        [ConfirmedByStaffId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE TABLE [ReferralBonuses] (
        [Id] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NOT NULL,
        [ReferrerContactId] uniqueidentifier NULL,
        [ReferrerStaffId] uniqueidentifier NULL,
        [ReferrerName] nvarchar(max) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [PaidAtUtc] datetime2 NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ReferralBonuses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReferralBonuses_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Commissions_DealId] ON [Commissions] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Contacts_Email] ON [Contacts] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Contact_Phone] ON [Contacts] ([PhoneNormalized]) WHERE [PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Deals_ContactId] ON [Deals] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Deals_LeadId] ON [Deals] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Deal_OneActivePerParcel] ON [Deals] ([ParcelId]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Documents_DealId] ON [Documents] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Documents_ParcelId] ON [Documents] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Interactions_LeadId] ON [Interactions] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_LandownerPayouts_DealId] ON [LandownerPayouts] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_LandownerPayouts_OwnerId] ON [LandownerPayouts] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Leads_ContactId] ON [Leads] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Lead_OneNegotiationPerParcel] ON [Leads] ([ParcelId]) WHERE [Stage] = ''Negotiation'' AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Outbox_CreatedAtUtc] ON [Outbox] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_ParcelPhotos_ParcelId] ON [ParcelPhotos] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Parcels_OwnerId] ON [Parcels] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Parcel_Label] ON [Parcels] ([Label]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_Payments_DealId] ON [Payments] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Payment_Receipt] ON [Payments] ([ReceiptNo]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_ReferralBonuses_DealId] ON [ReferralBonuses] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Settings_Key] ON [Settings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Staffs_UserId] ON [Staffs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    CREATE INDEX [IX_StageHistories_LeadId] ON [StageHistories] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116101911_Init_Tenant'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116101911_Init_Tenant', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117110000_AddDuplicateInquiries'
)
BEGIN
    CREATE TABLE [DuplicateInquiries] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [Details] nvarchar(max) NOT NULL,
        [IsDeleted] bit NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [ParcelId] uniqueidentifier NULL,
        [RecordedByStaffId] uniqueidentifier NULL,
        [Source] nvarchar(30) NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_DuplicateInquiries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DuplicateInquiries_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DuplicateInquiries_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117110000_AddDuplicateInquiries'
)
BEGIN
    CREATE INDEX [IX_DuplicateInquiries_ContactId_OccurredAtUtc] ON [DuplicateInquiries] ([ContactId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117110000_AddDuplicateInquiries'
)
BEGIN
    CREATE INDEX [IX_DuplicateInquiries_ParcelId] ON [DuplicateInquiries] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117110000_AddDuplicateInquiries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117110000_AddDuplicateInquiries', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    ALTER TABLE [Deals] DROP CONSTRAINT [FK_Deals_Leads_LeadId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    DROP INDEX [UX_Lead_OneNegotiationPerParcel] ON [Leads];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    DROP INDEX [IX_Deals_LeadId] ON [Deals];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    DROP INDEX [UX_Deal_OneActivePerParcel] ON [Deals];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    ALTER TABLE [Leads] ADD CONSTRAINT [AK_Leads_Id_ContactId_ParcelId] UNIQUE ([Id], [ContactId], [ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE TABLE [Branches] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    IF EXISTS (SELECT 1 FROM Staffs s LEFT JOIN Branches b ON b.Id = s.BranchId
               WHERE s.BranchId IS NOT NULL AND b.Id IS NULL)
    BEGIN
        DECLARE @count int = (SELECT COUNT(*) FROM Staffs s LEFT JOIN Branches b ON b.Id = s.BranchId
                              WHERE s.BranchId IS NOT NULL AND b.Id IS NULL);
        DECLARE @message nvarchar(2048) = CONCAT('Run A Part A blocked: Staffs.BranchId has ', @count, ' orphan IDs.');
        THROW 51001, @message, 1;
    END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Staffs_BranchId] ON [Staffs] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Parcels_AssignedStaffId] ON [Parcels] ([AssignedStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Leads_AssignedStaffId] ON [Leads] ([AssignedStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Leads_ParcelId] ON [Leads] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Lead_Id_ContactId_ParcelId] ON [Leads] ([Id], [ContactId], [ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Interactions_LoggedByStaffId] ON [Interactions] ([LoggedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Documents_UploadedByStaffId] ON [Documents] ([UploadedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Deals_AgentStaffId] ON [Deals] ([AgentStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Deals_ConfirmedByStaffId] ON [Deals] ([ConfirmedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Deals_LeadId_ContactId_ParcelId] ON [Deals] ([LeadId], [ContactId], [ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Deal_OneActivePerParcel] ON [Deals] ([ParcelId]) WHERE [IsActive] = 1 AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Contacts_AssignedStaffId] ON [Contacts] ([AssignedStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Contacts_ReferrerStaffId] ON [Contacts] ([ReferrerStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Commissions_RecipientStaffId] ON [Commissions] ([RecipientStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_ReferralBonuses_ReferrerStaffId] ON [ReferralBonuses] ([ReferrerStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Payments_RecordedByStaffId] ON [Payments] ([RecordedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_Payments_ConfirmedByStaffId] ON [Payments] ([ConfirmedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_StageHistories_ChangedByStaffId] ON [StageHistories] ([ChangedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    CREATE INDEX [IX_DuplicateInquiries_RecordedByStaffId] ON [DuplicateInquiries] ([RecordedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Branches_Name] ON [Branches] ([Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    ALTER TABLE [Deals] ADD CONSTRAINT [FK_Deals_Leads_LeadId_ContactId_ParcelId] FOREIGN KEY ([LeadId], [ContactId], [ParcelId]) REFERENCES [Leads] ([Id], [ContactId], [ParcelId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    ALTER TABLE [Staffs] ADD CONSTRAINT [FK_Staffs_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117123239_RunA_StaffBranchesAndIntegrity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117123239_RunA_StaffBranchesAndIntegrity', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    DECLARE @count int;
    DECLARE @message nvarchar(2048);

    SET @count = (SELECT COUNT(*) FROM Contacts c LEFT JOIN Staffs s ON s.Id = c.AssignedStaffId
                  WHERE c.AssignedStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Contacts.AssignedStaffId has ', @count, ' orphan IDs.'); THROW 51101, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Contacts c LEFT JOIN Staffs s ON s.Id = c.ReferrerStaffId
                  WHERE c.ReferrerStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Contacts.ReferrerStaffId has ', @count, ' orphan IDs.'); THROW 51102, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Commissions c LEFT JOIN Staffs s ON s.Id = c.RecipientStaffId
                  WHERE c.RecipientStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Commissions.RecipientStaffId has ', @count, ' orphan IDs.'); THROW 51103, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Deals d LEFT JOIN Staffs s ON s.Id = d.AgentStaffId
                  WHERE d.AgentStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Deals.AgentStaffId has ', @count, ' orphan IDs.'); THROW 51104, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Deals d LEFT JOIN Staffs s ON s.Id = d.ConfirmedByStaffId
                  WHERE d.ConfirmedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Deals.ConfirmedByStaffId has ', @count, ' orphan IDs.'); THROW 51105, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Documents d LEFT JOIN Staffs s ON s.Id = d.UploadedByStaffId
                  WHERE d.UploadedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Documents.UploadedByStaffId has ', @count, ' orphan IDs.'); THROW 51106, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM DuplicateInquiries i LEFT JOIN Staffs s ON s.Id = i.RecordedByStaffId
                  WHERE i.RecordedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: DuplicateInquiries.RecordedByStaffId has ', @count, ' orphan IDs.'); THROW 51107, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Interactions i LEFT JOIN Staffs s ON s.Id = i.LoggedByStaffId
                  WHERE i.LoggedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Interactions.LoggedByStaffId has ', @count, ' orphan IDs.'); THROW 51108, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Leads l LEFT JOIN Staffs s ON s.Id = l.AssignedStaffId
                  WHERE l.AssignedStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Leads.AssignedStaffId has ', @count, ' orphan IDs.'); THROW 51109, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Parcels p LEFT JOIN Staffs s ON s.Id = p.AssignedStaffId
                  WHERE p.AssignedStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Parcels.AssignedStaffId has ', @count, ' orphan IDs.'); THROW 51110, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Payments p LEFT JOIN Staffs s ON s.Id = p.RecordedByStaffId
                  WHERE p.RecordedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Payments.RecordedByStaffId has ', @count, ' orphan IDs.'); THROW 51111, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM Payments p LEFT JOIN Staffs s ON s.Id = p.ConfirmedByStaffId
                  WHERE p.ConfirmedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: Payments.ConfirmedByStaffId has ', @count, ' orphan IDs.'); THROW 51112, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM ReferralBonuses r LEFT JOIN Staffs s ON s.Id = r.ReferrerStaffId
                  WHERE r.ReferrerStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: ReferralBonuses.ReferrerStaffId has ', @count, ' orphan IDs.'); THROW 51113, @message, 1; END;

    SET @count = (SELECT COUNT(*) FROM StageHistories h LEFT JOIN Staffs s ON s.Id = h.ChangedByStaffId
                  WHERE h.ChangedByStaffId IS NOT NULL AND s.Id IS NULL);
    IF @count > 0 BEGIN SET @message = CONCAT('Run A Part B blocked: StageHistories.ChangedByStaffId has ', @count, ' orphan IDs.'); THROW 51114, @message, 1; END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Contacts] ADD CONSTRAINT [FK_Contacts_Staffs_AssignedStaffId] FOREIGN KEY ([AssignedStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Contacts] ADD CONSTRAINT [FK_Contacts_Staffs_ReferrerStaffId] FOREIGN KEY ([ReferrerStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Commissions] ADD CONSTRAINT [FK_Commissions_Staffs_RecipientStaffId] FOREIGN KEY ([RecipientStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Deals] ADD CONSTRAINT [FK_Deals_Staffs_AgentStaffId] FOREIGN KEY ([AgentStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Deals] ADD CONSTRAINT [FK_Deals_Staffs_ConfirmedByStaffId] FOREIGN KEY ([ConfirmedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Documents] ADD CONSTRAINT [FK_Documents_Staffs_UploadedByStaffId] FOREIGN KEY ([UploadedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [DuplicateInquiries] ADD CONSTRAINT [FK_DuplicateInquiries_Staffs_RecordedByStaffId] FOREIGN KEY ([RecordedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Interactions] ADD CONSTRAINT [FK_Interactions_Staffs_LoggedByStaffId] FOREIGN KEY ([LoggedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Leads] ADD CONSTRAINT [FK_Leads_Staffs_AssignedStaffId] FOREIGN KEY ([AssignedStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Parcels] ADD CONSTRAINT [FK_Parcels_Staffs_AssignedStaffId] FOREIGN KEY ([AssignedStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Staffs_RecordedByStaffId] FOREIGN KEY ([RecordedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Staffs_ConfirmedByStaffId] FOREIGN KEY ([ConfirmedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [ReferralBonuses] ADD CONSTRAINT [FK_ReferralBonuses_Staffs_ReferrerStaffId] FOREIGN KEY ([ReferrerStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    ALTER TABLE [StageHistories] ADD CONSTRAINT [FK_StageHistories_Staffs_ChangedByStaffId] FOREIGN KEY ([ChangedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130000_RunA_StaffForeignKeys'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117130000_RunA_StaffForeignKeys', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118053644_AddParcelPhotoData'
)
BEGIN
    CREATE TABLE [ParcelPhotoData] (
        [Id] uniqueidentifier NOT NULL,
        [ParcelPhotoId] uniqueidentifier NOT NULL,
        [ContentType] nvarchar(max) NOT NULL,
        [SizeBytes] int NOT NULL,
        [ImageBytes] varbinary(max) NOT NULL,
        [ThumbnailBytes] varbinary(max) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ParcelPhotoData] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ParcelPhotoData_ParcelPhotos_ParcelPhotoId] FOREIGN KEY ([ParcelPhotoId]) REFERENCES [ParcelPhotos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118053644_AddParcelPhotoData'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ParcelPhotoData_ParcelPhotoId] ON [ParcelPhotoData] ([ParcelPhotoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118053644_AddParcelPhotoData'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118053644_AddParcelPhotoData', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    ALTER TABLE [Deals] ADD [RefundedAmount] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    ALTER TABLE [Deals] ADD [TerminatedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    ALTER TABLE [Deals] ADD [TerminatedByStaffId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    ALTER TABLE [Deals] ADD [TerminationMoneyOutcome] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    ALTER TABLE [Deals] ADD [TerminationReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118090246_AddDealTermination'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118090246_AddDealTermination', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119035759_S1_ContactEmailUnique'
)
BEGIN
    DECLARE @duplicateGroupCount int;
    DECLARE @blankRowCount int;

    SELECT @duplicateGroupCount = COUNT(*)
    FROM
    (
        SELECT LOWER(LTRIM(RTRIM(Email))) AS NormalizedEmail
        FROM dbo.Contacts
        WHERE IsDeleted = 0
          AND Email IS NOT NULL
        GROUP BY LOWER(LTRIM(RTRIM(Email)))
        HAVING COUNT(*) > 1
    ) AS DuplicateEmails;

    SELECT @blankRowCount = COUNT(*)
    FROM dbo.Contacts
    WHERE IsDeleted = 0
      AND Email IS NOT NULL
      AND LTRIM(RTRIM(Email)) = '';

    IF @duplicateGroupCount > 0 OR @blankRowCount > 0
    BEGIN
        DECLARE @message nvarchar(2048) = CONCAT(
            'Cannot create UX_Contact_Email on Contacts.Email: ',
            @duplicateGroupCount, ' duplicate normalized group(s), ',
            @blankRowCount, ' non-null blank row(s). Merge or correct these rows and rerun. No rows were changed.');
        THROW 51020, @message, 1;
    END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119035759_S1_ContactEmailUnique'
)
BEGIN
    DROP INDEX [IX_Contacts_Email] ON [Contacts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119035759_S1_ContactEmailUnique'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Contact_Email] ON [Contacts] ([Email]) WHERE [Email] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119035759_S1_ContactEmailUnique'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119035759_S1_ContactEmailUnique', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    ALTER TABLE [LandownerPayouts] ADD [RecordedByStaffId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    CREATE INDEX [IX_LandownerPayouts_RecordedByStaffId] ON [LandownerPayouts] ([RecordedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    CREATE INDEX [IX_Deals_TerminatedByStaffId] ON [Deals] ([TerminatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    DECLARE @orphanCount int;
    SELECT @orphanCount = COUNT(*)
    FROM [Deals] AS d
    LEFT JOIN [Staffs] AS s ON s.[Id] = d.[TerminatedByStaffId]
    WHERE d.[TerminatedByStaffId] IS NOT NULL AND s.[Id] IS NULL;

    IF @orphanCount > 0
    BEGIN
        DECLARE @message nvarchar(2048) =
            N'Cannot add Deals.TerminatedByStaffId FK: '
            + CONVERT(nvarchar(20), @orphanCount)
            + N' orphan row(s) reference missing Staffs.Id. Correct the rows and rerun the migration.';
        ;THROW 51000, @message, 1;
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    ALTER TABLE [Deals] ADD CONSTRAINT [FK_Deals_Staffs_TerminatedByStaffId] FOREIGN KEY ([TerminatedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    ALTER TABLE [LandownerPayouts] ADD CONSTRAINT [FK_LandownerPayouts_Staffs_RecordedByStaffId] FOREIGN KEY ([RecordedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119041938_L1_LandownerPayouts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119041938_L1_LandownerPayouts', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119045039_L2_Documents'
)
BEGIN
    DECLARE @violatingCount bigint;
    SELECT @violatingCount = COUNT_BIG(*)
    FROM [Documents]
    WHERE ([DealId] IS NULL AND [ParcelId] IS NULL)
       OR ([DealId] IS NOT NULL AND [ParcelId] IS NOT NULL);
    IF @violatingCount > 0
    BEGIN
        DECLARE @message nvarchar(2048);
        SET @message = CONCAT(
            N'L2_Documents blocked: Documents contains ',
            @violatingCount,
            N' row(s) that do not reference exactly one deal or parcel. Correct the rows and rerun.');
        ;THROW 51000, @message, 1;
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119045039_L2_Documents'
)
BEGIN
    CREATE TABLE [DocumentData] (
        [Id] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [SizeBytes] int NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_DocumentData] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DocumentData_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [Documents] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119045039_L2_Documents'
)
BEGIN
    EXEC(N'ALTER TABLE [Documents] ADD CONSTRAINT [CK_Documents_ExactlyOneTarget] CHECK (([DealId] IS NOT NULL AND [ParcelId] IS NULL) OR ([DealId] IS NULL AND [ParcelId] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119045039_L2_Documents'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DocumentData_DocumentId] ON [DocumentData] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119045039_L2_Documents'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119045039_L2_Documents', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128082806_InteractionDirection'
)
BEGIN
    ALTER TABLE [Interactions] ADD [Direction] nvarchar(30) NOT NULL DEFAULT N'Unknown';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128082806_InteractionDirection'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128082806_InteractionDirection', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE TABLE [Campaigns] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [ParcelId] uniqueidentifier NULL,
        [Offer] nvarchar(200) NOT NULL,
        [ValidFromUtc] datetime2 NOT NULL,
        [ValidToUtc] datetime2 NOT NULL,
        [Channel] nvarchar(30) NOT NULL,
        [Subject] nvarchar(200) NULL,
        [Body] nvarchar(2000) NOT NULL,
        [AudienceJson] nvarchar(2000) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ReviewNote] nvarchar(500) NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [SubmittedByStaffId] uniqueidentifier NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewedByStaffId] uniqueidentifier NULL,
        [RecipientCount] int NOT NULL,
        [MarkedSentAtUtc] datetime2 NULL,
        [MarkedSentByStaffId] uniqueidentifier NULL,
        [CreatedByStaffId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Campaigns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Campaigns_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Campaigns_Staffs_CreatedByStaffId] FOREIGN KEY ([CreatedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE TABLE [MessageLogs] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [CampaignId] uniqueidentifier NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [DealId] uniqueidentifier NULL,
        [Channel] nvarchar(30) NOT NULL,
        [Address] nvarchar(200) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Reason] nvarchar(200) NULL,
        [QueuedAtUtc] datetime2 NOT NULL,
        [SentAtUtc] datetime2 NULL,
        [SentVia] nvarchar(40) NULL,
        [BranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_MessageLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MessageLogs_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MessageLogs_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MessageLogs_Deals_DealId] FOREIGN KEY ([DealId]) REFERENCES [Deals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_Campaigns_CreatedByStaffId] ON [Campaigns] ([CreatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_Campaigns_ParcelId] ON [Campaigns] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_Campaigns_Status_UpdatedAtUtc] ON [Campaigns] ([Status], [UpdatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MessageLogs_CampaignId_ContactId] ON [MessageLogs] ([CampaignId], [ContactId]) WHERE [CampaignId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_MessageLogs_ContactId_QueuedAtUtc] ON [MessageLogs] ([ContactId], [QueuedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_MessageLogs_DealId] ON [MessageLogs] ([DealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    CREATE INDEX [IX_MessageLogs_Status_QueuedAtUtc] ON [MessageLogs] ([Status], [QueuedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128093045_Campaigns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128093045_Campaigns', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201002034_CampaignPromotions'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [PromotionsJson] nvarchar(1000) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201002034_CampaignPromotions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201002034_CampaignPromotions', N'10.0.15');
END;

COMMIT;
GO

