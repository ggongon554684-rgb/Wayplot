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
    VALUES (N'20261116101911_Init_Tenant', N'10.0.16');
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
    VALUES (N'20261117110000_AddDuplicateInquiries', N'10.0.16');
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
    VALUES (N'20261117123239_RunA_StaffBranchesAndIntegrity', N'10.0.16');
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
    VALUES (N'20261117130000_RunA_StaffForeignKeys', N'10.0.16');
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
    VALUES (N'20261118053644_AddParcelPhotoData', N'10.0.16');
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
    VALUES (N'20261118090246_AddDealTermination', N'10.0.16');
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
    VALUES (N'20261119035759_S1_ContactEmailUnique', N'10.0.16');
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
    VALUES (N'20261119041938_L1_LandownerPayouts', N'10.0.16');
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
    VALUES (N'20261119045039_L2_Documents', N'10.0.16');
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
    VALUES (N'20261128082806_InteractionDirection', N'10.0.16');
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
    VALUES (N'20261128093045_Campaigns', N'10.0.16');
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
    VALUES (N'20261201002034_CampaignPromotions', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261201123432_AddServiceCases', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202071749_ArchiveServiceCases'
)
BEGIN
    ALTER TABLE [ServiceCases] ADD [ArchiveReason] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202071749_ArchiveServiceCases'
)
BEGIN
    ALTER TABLE [ServiceCases] ADD [ArchivedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202071749_ArchiveServiceCases'
)
BEGIN
    ALTER TABLE [ServiceCases] ADD [ArchivedByStaffId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202071749_ArchiveServiceCases'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202071749_ArchiveServiceCases', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261210144257_Phase4CampaignDeletion', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261210151558_Phase4cCampaignPromotions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210153514_Phase5MessageLogKindTarget'
)
BEGIN
    EXEC(N'ALTER TABLE [MessageLogs] ADD CONSTRAINT [CK_MessageLogs_KindTarget] CHECK (([Kind] = N''Promo'' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR ([Kind] = N''PaymentReminder'' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210153514_Phase5MessageLogKindTarget'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210153514_Phase5MessageLogKindTarget', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261211034814_CampaignRedesign', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    UPDATE [ReferralBonuses]
    SET [ReferrerName] = LEFT([ReferrerName], 150)
    WHERE LEN([ReferrerName]) > 150;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ReferralBonuses]') AND [c].[name] = N'ReferrerName');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [ReferralBonuses] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [ReferralBonuses] ALTER COLUMN [ReferrerName] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ReferralBonuses] ADD [ExternalReferrerId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ReferralBonuses] ADD [ReferrerKind] nvarchar(30) NOT NULL DEFAULT N'External';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Commissions] ADD [RecipientKind] nvarchar(30) NOT NULL DEFAULT N'Staff';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [AudienceFilterSet] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD [AudienceFilterSource] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [ActionDismissals] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [Signature] nvarchar(200) NOT NULL,
        [DismissedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ActionDismissals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionDismissals_Staffs_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [CampaignFilterParcels] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CampaignFilterParcels] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CampaignFilterParcels_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CampaignFilterParcels_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [CampaignFilterTemperatures] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [Temperature] nvarchar(30) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CampaignFilterTemperatures] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CampaignFilterTemperatures_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [CommissionRuleVersions] (
        [Id] uniqueidentifier NOT NULL,
        [RuleVersion] int NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [ChangedBy] nvarchar(100) NOT NULL,
        [CommissionType] nvarchar(30) NOT NULL,
        [CommissionAmount] decimal(18,2) NOT NULL,
        [AgentSharePercent] decimal(18,2) NOT NULL,
        [CompanySharePercent] decimal(18,2) NOT NULL,
        [BranchManagerSharePercent] decimal(18,2) NOT NULL,
        [ReferralType] nvarchar(30) NOT NULL,
        [ReferralAmount] decimal(18,2) NOT NULL,
        [PayableTiming] nvarchar(30) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CommissionRuleVersions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [ExternalReferrers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [PhoneNormalized] nvarchar(11) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ExternalReferrers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [Utilities] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(60) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Utilities] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [CommissionRuleAgentOverrides] (
        [Id] uniqueidentifier NOT NULL,
        [RuleVersionId] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [CalculationType] nvarchar(30) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CommissionRuleAgentOverrides] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CommissionRuleAgentOverrides_CommissionRuleVersions_RuleVersionId] FOREIGN KEY ([RuleVersionId]) REFERENCES [CommissionRuleVersions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CommissionRuleAgentOverrides_Staffs_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [CommissionRuleParcelOverrides] (
        [Id] uniqueidentifier NOT NULL,
        [RuleVersionId] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [CalculationType] nvarchar(30) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_CommissionRuleParcelOverrides] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CommissionRuleParcelOverrides_CommissionRuleVersions_RuleVersionId] FOREIGN KEY ([RuleVersionId]) REFERENCES [CommissionRuleVersions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CommissionRuleParcelOverrides_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [ContactReferrals] (
        [Id] uniqueidentifier NOT NULL,
        [ContactId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [ReferrerContactId] uniqueidentifier NULL,
        [ReferrerStaffId] uniqueidentifier NULL,
        [ExternalReferrerId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ContactReferrals] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ContactReferrals_ExactlyOneReferrer] CHECK (([Kind] = N'Contact' AND [ReferrerContactId] IS NOT NULL AND [ReferrerContactId] <> [ContactId] AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([Kind] = N'Staff' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([Kind] = N'External' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL)),
        CONSTRAINT [FK_ContactReferrals_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ContactReferrals_Contacts_ReferrerContactId] FOREIGN KEY ([ReferrerContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ContactReferrals_ExternalReferrers_ExternalReferrerId] FOREIGN KEY ([ExternalReferrerId]) REFERENCES [ExternalReferrers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ContactReferrals_Staffs_ReferrerStaffId] FOREIGN KEY ([ReferrerStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE TABLE [ParcelUtilities] (
        [Id] uniqueidentifier NOT NULL,
        [ParcelId] uniqueidentifier NOT NULL,
        [UtilityId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        [Version] int NOT NULL,
        [SyncStatus] nvarchar(30) NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ParcelUtilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ParcelUtilities_Parcels_ParcelId] FOREIGN KEY ([ParcelId]) REFERENCES [Parcels] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ParcelUtilities_Utilities_UtilityId] FOREIGN KEY ([UtilityId]) REFERENCES [Utilities] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC sp_executesql N'DECLARE @nowUtc DATETIME2 = SYSUTCDATETIME();

    -- 2a. Backfill ActionDismissals from Settings[''action-dismissals.v1''] (N-17).
    IF EXISTS (SELECT 1 FROM [Settings] WHERE [Key] = N''action-dismissals.v1'' AND [IsDeleted] = 0 AND ISJSON([Value]) = 1)
    BEGIN
        ;WITH raw_dismissals AS (
            SELECT
                TRY_CAST(j.[StaffId] AS UNIQUEIDENTIFIER) AS StaffId,
                LEFT(LTRIM(RTRIM(j.[Signature])), 200) AS Signature,
                ISNULL(TRY_CAST(j.[DismissedAtUtc] AS DATETIME2), @nowUtc) AS DismissedAtUtc
            FROM [Settings] s
            CROSS APPLY OPENJSON(s.[Value]) WITH (
                [Signature] NVARCHAR(200) ''$.Signature'',
                [DismissedAtUtc] NVARCHAR(64) ''$.DismissedAtUtc'',
                [StaffId] NVARCHAR(64) ''$.StaffId''
            ) j
            WHERE s.[Key] = N''action-dismissals.v1''
              AND s.[IsDeleted] = 0
              AND ISJSON(s.[Value]) = 1
        ),
        deduped AS (
            SELECT
                r.StaffId,
                r.Signature,
                r.DismissedAtUtc,
                ROW_NUMBER() OVER (PARTITION BY r.StaffId, r.Signature ORDER BY r.DismissedAtUtc DESC) AS rn
            FROM raw_dismissals r
            INNER JOIN [Staffs] st ON st.[Id] = r.StaffId
            WHERE r.Signature IS NOT NULL AND LEN(r.Signature) > 0
        )
        INSERT INTO [ActionDismissals] ([Id], [StaffId], [Signature], [DismissedAtUtc], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
        SELECT NEWID(), d.StaffId, d.Signature, d.DismissedAtUtc, d.DismissedAtUtc, N''3nf-migration'', d.DismissedAtUtc, N''3nf-migration'', 1, N''Pending'', 0
        FROM deduped d
        WHERE d.rn = 1;

        UPDATE [Settings]
        SET [IsDeleted] = 1, [UpdatedAtUtc] = @nowUtc, [UpdatedBy] = N''3nf-migration'', [Version] = [Version] + 1
        WHERE [Key] = N''action-dismissals.v1'' AND [IsDeleted] = 0;
    END

    -- 2b. Backfill CommissionRuleVersions & Agent/Parcel Override junctions from Settings[''deals.commission-rules''] (N-17).
    IF EXISTS (SELECT 1 FROM [Settings] WHERE [Key] = N''deals.commission-rules'' AND [IsDeleted] = 0 AND ISJSON([Value]) = 1)
    BEGIN
        DECLARE @ruleMap TABLE (
            RuleVersion INT PRIMARY KEY,
            RecordId UNIQUEIDENTIFIER NOT NULL,
            OverridesJson NVARCHAR(MAX) NULL
        );

        ;WITH history_rows AS (
            SELECT
                TRY_CAST(h.[Version] AS INT) AS RuleVersion,
                ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) AS ChangedAtUtc,
                LEFT(ISNULL(NULLIF(LTRIM(RTRIM(h.[ChangedBy])), N''''), N''3nf-migration''), 100) AS ChangedBy,
                CASE h.[CommissionType]
                    WHEN N''0'' THEN N''Fixed'' WHEN N''Fixed'' THEN N''Fixed''
                    ELSE N''Percent''
                END AS CommissionType,
                ISNULL(TRY_CAST(h.[CommissionAmount] AS DECIMAL(18,2)), 5.00) AS CommissionAmount,
                ISNULL(TRY_CAST(h.[AgentSharePercent] AS DECIMAL(18,2)), 50.00) AS AgentSharePercent,
                ISNULL(TRY_CAST(h.[CompanySharePercent] AS DECIMAL(18,2)), 50.00) AS CompanySharePercent,
                ISNULL(TRY_CAST(h.[BranchManagerSharePercent] AS DECIMAL(18,2)), 0.00) AS BranchManagerSharePercent,
                CASE h.[ReferralType]
                    WHEN N''1'' THEN N''Percent'' WHEN N''Percent'' THEN N''Percent''
                    ELSE N''Fixed''
                END AS ReferralType,
                ISNULL(TRY_CAST(h.[ReferralAmount] AS DECIMAL(18,2)), 100.00) AS ReferralAmount,
                CASE h.[PayableTiming]
                    WHEN N''0'' THEN N''OnConfirmation'' WHEN N''OnConfirmation'' THEN N''OnConfirmation''
                    ELSE N''AfterDownPayment''
                END AS PayableTiming,
                h.[Overrides] AS OverridesJson,
                ROW_NUMBER() OVER (PARTITION BY TRY_CAST(h.[Version] AS INT) ORDER BY ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) DESC) AS rn
            FROM [Settings] s
            CROSS APPLY OPENJSON(s.[Value], ''$.History'') WITH (
                [Version] NVARCHAR(32) ''$.Version'',
                [ChangedAtUtc] NVARCHAR(64) ''$.ChangedAtUtc'',
                [ChangedBy] NVARCHAR(100) ''$.ChangedBy'',
                [CommissionType] NVARCHAR(30) ''$.CommissionType'',
                [CommissionAmount] NVARCHAR(64) ''$.CommissionAmount'',
                [AgentSharePercent] NVARCHAR(64) ''$.AgentSharePercent'',
                [CompanySharePercent] NVARCHAR(64) ''$.CompanySharePercent'',
                [BranchManagerSharePercent] NVARCHAR(64) ''$.BranchManagerSharePercent'',
                [ReferralType] NVARCHAR(30) ''$.ReferralType'',
                [ReferralAmount] NVARCHAR(64) ''$.ReferralAmount'',
                [PayableTiming] NVARCHAR(30) ''$.PayableTiming'',
                [Overrides] NVARCHAR(MAX) ''$.Overrides'' AS JSON
            ) h
            WHERE s.[Key] = N''deals.commission-rules''
              AND s.[IsDeleted] = 0
              AND ISJSON(s.[Value]) = 1
        ),
        materialized AS (
            SELECT NEWID() AS RecordId, *
            FROM history_rows
            WHERE rn = 1 AND RuleVersion IS NOT NULL AND RuleVersion > 0
        )
        INSERT INTO @ruleMap (RuleVersion, RecordId, OverridesJson)
        SELECT RecordId_src.RuleVersion, RecordId_src.RecordId, RecordId_src.OverridesJson
        FROM (
            SELECT RuleVersion, RecordId, OverridesJson FROM materialized
        ) RecordId_src;

        ;WITH history_rows AS (
            SELECT
                TRY_CAST(h.[Version] AS INT) AS RuleVersion,
                ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) AS ChangedAtUtc,
                LEFT(ISNULL(NULLIF(LTRIM(RTRIM(h.[ChangedBy])), N''''), N''3nf-migration''), 100) AS ChangedBy,
                CASE h.[CommissionType]
                    WHEN N''0'' THEN N''Fixed'' WHEN N''Fixed'' THEN N''Fixed''
                    ELSE N''Percent''
                END AS CommissionType,
                ISNULL(TRY_CAST(h.[CommissionAmount] AS DECIMAL(18,2)), 5.00) AS CommissionAmount,
                ISNULL(TRY_CAST(h.[AgentSharePercent] AS DECIMAL(18,2)), 50.00) AS AgentSharePercent,
                ISNULL(TRY_CAST(h.[CompanySharePercent] AS DECIMAL(18,2)), 50.00) AS CompanySharePercent,
                ISNULL(TRY_CAST(h.[BranchManagerSharePercent] AS DECIMAL(18,2)), 0.00) AS BranchManagerSharePercent,
                CASE h.[ReferralType]
                    WHEN N''1'' THEN N''Percent'' WHEN N''Percent'' THEN N''Percent''
                    ELSE N''Fixed''
                END AS ReferralType,
                ISNULL(TRY_CAST(h.[ReferralAmount] AS DECIMAL(18,2)), 100.00) AS ReferralAmount,
                CASE h.[PayableTiming]
                    WHEN N''0'' THEN N''OnConfirmation'' WHEN N''OnConfirmation'' THEN N''OnConfirmation''
                    ELSE N''AfterDownPayment''
                END AS PayableTiming,
                ROW_NUMBER() OVER (PARTITION BY TRY_CAST(h.[Version] AS INT) ORDER BY ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) DESC) AS rn
            FROM [Settings] s
            CROSS APPLY OPENJSON(s.[Value], ''$.History'') WITH (
                [Version] NVARCHAR(32) ''$.Version'',
                [ChangedAtUtc] NVARCHAR(64) ''$.ChangedAtUtc'',
                [ChangedBy] NVARCHAR(100) ''$.ChangedBy'',
                [CommissionType] NVARCHAR(30) ''$.CommissionType'',
                [CommissionAmount] NVARCHAR(64) ''$.CommissionAmount'',
                [AgentSharePercent] NVARCHAR(64) ''$.AgentSharePercent'',
                [CompanySharePercent] NVARCHAR(64) ''$.CompanySharePercent'',
                [BranchManagerSharePercent] NVARCHAR(64) ''$.BranchManagerSharePercent'',
                [ReferralType] NVARCHAR(30) ''$.ReferralType'',
                [ReferralAmount] NVARCHAR(64) ''$.ReferralAmount'',
                [PayableTiming] NVARCHAR(30) ''$.PayableTiming''
            ) h
            WHERE s.[Key] = N''deals.commission-rules''
              AND s.[IsDeleted] = 0
              AND ISJSON(s.[Value]) = 1
        )
        INSERT INTO [CommissionRuleVersions] (
            [Id], [RuleVersion], [ChangedAtUtc], [ChangedBy], [CommissionType], [CommissionAmount],
            [AgentSharePercent], [CompanySharePercent], [BranchManagerSharePercent],
            [ReferralType], [ReferralAmount], [PayableTiming],
            [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
        SELECT
            m.RecordId, h.RuleVersion, h.ChangedAtUtc, h.ChangedBy, h.CommissionType, h.CommissionAmount,
            h.AgentSharePercent, h.CompanySharePercent, h.BranchManagerSharePercent,
            h.ReferralType, h.ReferralAmount, h.PayableTiming,
            h.ChangedAtUtc, h.ChangedBy, h.ChangedAtUtc, h.ChangedBy, 1, N''Pending'', 0
        FROM history_rows h
        INNER JOIN @ruleMap m ON m.RuleVersion = h.RuleVersion
        WHERE h.rn = 1;

        ;WITH agent_ov AS (
            SELECT
                m.RecordId AS RuleVersionId,
                TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) AS StaffId,
                CASE o.[Type] WHEN N''0'' THEN N''Fixed'' WHEN N''Fixed'' THEN N''Fixed'' ELSE N''Percent'' END AS CalculationType,
                ISNULL(TRY_CAST(o.[Amount] AS DECIMAL(18,2)), 0.00) AS Amount,
                ROW_NUMBER() OVER (PARTITION BY m.RecordId, TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) ORDER BY m.RecordId) AS rn
            FROM @ruleMap m
            CROSS APPLY OPENJSON(m.OverridesJson) WITH (
                [Scope] NVARCHAR(30) ''$.Scope'',
                [TargetId] NVARCHAR(64) ''$.TargetId'',
                [Type] NVARCHAR(30) ''$.Type'',
                [Amount] NVARCHAR(64) ''$.Amount''
            ) o
            WHERE m.OverridesJson IS NOT NULL AND ISJSON(m.OverridesJson) = 1
              AND o.[Scope] IN (N''0'', N''Agent'')
        )
        INSERT INTO [CommissionRuleAgentOverrides] (
            [Id], [RuleVersionId], [StaffId], [CalculationType], [Amount],
            [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
        SELECT
            NEWID(), a.RuleVersionId, a.StaffId, a.CalculationType, a.Amount,
            @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
        FROM agent_ov a
        INNER JOIN [Staffs] st ON st.[Id] = a.StaffId
        WHERE a.rn = 1;

        ;WITH parcel_ov AS (
            SELECT
                m.RecordId AS RuleVersionId,
                TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) AS ParcelId,
                CASE o.[Type] WHEN N''0'' THEN N''Fixed'' WHEN N''Fixed'' THEN N''Fixed'' ELSE N''Percent'' END AS CalculationType,
                ISNULL(TRY_CAST(o.[Amount] AS DECIMAL(18,2)), 0.00) AS Amount,
                ROW_NUMBER() OVER (PARTITION BY m.RecordId, TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) ORDER BY m.RecordId) AS rn
            FROM @ruleMap m
            CROSS APPLY OPENJSON(m.OverridesJson) WITH (
                [Scope] NVARCHAR(30) ''$.Scope'',
                [TargetId] NVARCHAR(64) ''$.TargetId'',
                [Type] NVARCHAR(30) ''$.Type'',
                [Amount] NVARCHAR(64) ''$.Amount''
            ) o
            WHERE m.OverridesJson IS NOT NULL AND ISJSON(m.OverridesJson) = 1
              AND o.[Scope] IN (N''1'', N''Parcel'')
        )
        INSERT INTO [CommissionRuleParcelOverrides] (
            [Id], [RuleVersionId], [ParcelId], [CalculationType], [Amount],
            [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
        SELECT
            NEWID(), p.RuleVersionId, p.ParcelId, p.CalculationType, p.Amount,
            @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
        FROM parcel_ov p
        INNER JOIN [Parcels] pa ON pa.[Id] = p.ParcelId
        WHERE p.rn = 1;

        UPDATE [Settings]
        SET [IsDeleted] = 1, [UpdatedAtUtc] = @nowUtc, [UpdatedBy] = N''3nf-migration'', [Version] = [Version] + 1
        WHERE [Key] = N''deals.commission-rules'' AND [IsDeleted] = 0;
    END

    -- 2c. Backfill Utilities + ParcelUtilities M:N junction from Parcels.Utilities (N-10).
    ;WITH split_utils AS (
        SELECT DISTINCT
            p.[Id] AS ParcelId,
            LEFT(LTRIM(RTRIM(s.[value])), 60) AS UtilityName
        FROM [Parcels] p
        CROSS APPLY STRING_SPLIT(REPLACE(REPLACE(ISNULL(p.[Utilities], N''''), N'';'', N'',''), N''/'', N'',''), N'','') s
        WHERE LEN(LTRIM(RTRIM(s.[value]))) > 0
    ),
    distinct_names AS (
        SELECT
            UtilityName,
            ROW_NUMBER() OVER (PARTITION BY LOWER(UtilityName) ORDER BY UtilityName) AS rn
        FROM (SELECT DISTINCT UtilityName FROM split_utils) u
    )
    INSERT INTO [Utilities] ([Id], [Name], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), d.UtilityName, @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM distinct_names d
    WHERE d.rn = 1
      AND NOT EXISTS (SELECT 1 FROM [Utilities] u WHERE LOWER(u.[Name]) = LOWER(d.UtilityName) AND u.[IsDeleted] = 0);

    ;WITH split_utils AS (
        SELECT DISTINCT
            p.[Id] AS ParcelId,
            LEFT(LTRIM(RTRIM(s.[value])), 60) AS UtilityName
        FROM [Parcels] p
        CROSS APPLY STRING_SPLIT(REPLACE(REPLACE(ISNULL(p.[Utilities], N''''), N'';'', N'',''), N''/'', N'',''), N'','') s
        WHERE LEN(LTRIM(RTRIM(s.[value]))) > 0
    ),
    links AS (
        SELECT DISTINCT
            su.ParcelId,
            u.[Id] AS UtilityId
        FROM split_utils su
        INNER JOIN [Utilities] u ON LOWER(u.[Name]) = LOWER(su.UtilityName) AND u.[IsDeleted] = 0
    )
    INSERT INTO [ParcelUtilities] ([Id], [ParcelId], [UtilityId], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), l.ParcelId, l.UtilityId, @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM links l;

    -- 2d. Backfill ExternalReferrers and ContactReferrals from Contacts (N-03).
    -- Contact-based referrals
    INSERT INTO [ContactReferrals] (
        [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
        [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT
        NEWID(), c.[Id], N''Contact'', c.[ReferrerContactId], NULL, NULL,
        c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], 1, N''Pending'', c.[IsDeleted]
    FROM [Contacts] c
    INNER JOIN [Contacts] rc ON rc.[Id] = c.[ReferrerContactId]
    WHERE c.[ReferrerContactId] IS NOT NULL
      AND c.[ReferrerContactId] <> c.[Id];

    -- Staff-based referrals (when no valid contact referral was migrated)
    INSERT INTO [ContactReferrals] (
        [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
        [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT
        NEWID(), c.[Id], N''Staff'', NULL, c.[ReferrerStaffId], NULL,
        c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], 1, N''Pending'', c.[IsDeleted]
    FROM [Contacts] c
    INNER JOIN [Staffs] rs ON rs.[Id] = c.[ReferrerStaffId]
    WHERE c.[ReferrerStaffId] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id]);

    -- External referrers from Contacts
    ;WITH ext_src AS (
        SELECT
            c.[Id] AS ContactId,
            LEFT(LTRIM(RTRIM(c.[ReferrerName])), 150) AS FullName,
            LEFT(ISNULL(LTRIM(RTRIM(c.[ReferrerPhone])), N''''), 30) AS Phone,
            CASE
                WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''')) = 11
                 AND REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''') LIKE N''09[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]''
                THEN REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''')
                ELSE NULL
            END AS PhoneNormalized
        FROM [Contacts] c
        WHERE NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id])
          AND LEN(LTRIM(RTRIM(ISNULL(c.[ReferrerName], N'''')))) > 0
    ),
    ext_dedup AS (
        SELECT
            FullName,
            Phone,
            PhoneNormalized,
            ROW_NUMBER() OVER (
                PARTITION BY ISNULL(PhoneNormalized, N''NAME:'' + LOWER(FullName) + N''|'' + Phone)
                ORDER BY ContactId
            ) AS rn
        FROM ext_src
    )
    INSERT INTO [ExternalReferrers] ([Id], [FullName], [Phone], [PhoneNormalized], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), e.FullName, e.Phone, e.PhoneNormalized, @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM ext_dedup e
    WHERE e.rn = 1;

    ;WITH ext_src AS (
        SELECT
            c.[Id] AS ContactId,
            c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], c.[IsDeleted],
            LEFT(LTRIM(RTRIM(c.[ReferrerName])), 150) AS FullName,
            LEFT(ISNULL(LTRIM(RTRIM(c.[ReferrerPhone])), N''''), 30) AS Phone,
            CASE
                WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''')) = 11
                 AND REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''') LIKE N''09[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]''
                THEN REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''''), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N'''')
                ELSE NULL
            END AS PhoneNormalized
        FROM [Contacts] c
        WHERE NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id])
          AND LEN(LTRIM(RTRIM(ISNULL(c.[ReferrerName], N'''')))) > 0
    )
    INSERT INTO [ContactReferrals] (
        [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
        [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT
        NEWID(), s.ContactId, N''External'', NULL, NULL, er.[Id],
        s.CreatedAtUtc, s.CreatedBy, s.UpdatedAtUtc, s.UpdatedBy, 1, N''Pending'', s.IsDeleted
    FROM ext_src s
    CROSS APPLY (
        SELECT TOP 1 e.[Id]
        FROM [ExternalReferrers] e
        WHERE (s.PhoneNormalized IS NOT NULL AND e.[PhoneNormalized] = s.PhoneNormalized)
           OR (s.PhoneNormalized IS NULL AND e.[PhoneNormalized] IS NULL AND LOWER(e.[FullName]) = LOWER(s.FullName) AND e.[Phone] = s.Phone)
        ORDER BY e.[Id]
    ) er;

    -- 2e. Backfill ReferralBonuses.{ReferrerKind, ExternalReferrerId} and dedupe per DealId (N-04).
    UPDATE rb
    SET rb.[ReferrerKind] = N''Contact'',
        rb.[ReferrerStaffId] = NULL,
        rb.[ExternalReferrerId] = NULL
    FROM [ReferralBonuses] rb
    WHERE rb.[ReferrerContactId] IS NOT NULL
      AND EXISTS (SELECT 1 FROM [Contacts] c WHERE c.[Id] = rb.[ReferrerContactId]);

    UPDATE rb
    SET rb.[ReferrerKind] = N''Staff'',
        rb.[ReferrerContactId] = NULL,
        rb.[ExternalReferrerId] = NULL
    FROM [ReferralBonuses] rb
    WHERE (rb.[ReferrerContactId] IS NULL OR NOT EXISTS (SELECT 1 FROM [Contacts] c WHERE c.[Id] = rb.[ReferrerContactId]))
      AND rb.[ReferrerStaffId] IS NOT NULL
      AND EXISTS (SELECT 1 FROM [Staffs] st WHERE st.[Id] = rb.[ReferrerStaffId]);

    -- Remaining ReferralBonuses are External: link to ContactReferral.ExternalReferrerId when present.
    UPDATE rb
    SET rb.[ReferrerKind] = N''External'',
        rb.[ReferrerContactId] = NULL,
        rb.[ReferrerStaffId] = NULL,
        rb.[ExternalReferrerId] = cr.[ExternalReferrerId]
    FROM [ReferralBonuses] rb
    INNER JOIN [Deals] d ON d.[Id] = rb.[DealId]
    INNER JOIN [ContactReferrals] cr ON cr.[ContactId] = d.[ContactId] AND cr.[ExternalReferrerId] IS NOT NULL
    WHERE rb.[ReferrerKind] NOT IN (N''Contact'', N''Staff'')
       OR (rb.[ReferrerKind] = N''Contact'' AND rb.[ReferrerContactId] IS NULL)
       OR (rb.[ReferrerKind] = N''Staff'' AND rb.[ReferrerStaffId] IS NULL);

    -- Any external bonus still missing ExternalReferrerId gets a dedicated ExternalReferrers record from its name snapshot.
    INSERT INTO [ExternalReferrers] ([Id], [FullName], [Phone], [PhoneNormalized], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT DISTINCT
        NEWID(),
        LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''''), N''External referrer''), 150),
        N'''',
        NULL,
        @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM [ReferralBonuses] rb
    WHERE rb.[ReferrerKind] = N''External''
      AND rb.[ExternalReferrerId] IS NULL
      AND NOT EXISTS (
          SELECT 1 FROM [ExternalReferrers] e
          WHERE e.[PhoneNormalized] IS NULL
            AND e.[Phone] = N''''
            AND LOWER(e.[FullName]) = LOWER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''''), N''External referrer''), 150))
      );

    UPDATE rb
    SET rb.[ReferrerKind] = N''External'',
        rb.[ReferrerContactId] = NULL,
        rb.[ReferrerStaffId] = NULL,
        rb.[ExternalReferrerId] = er.[Id]
    FROM [ReferralBonuses] rb
    CROSS APPLY (
        SELECT TOP 1 e.[Id]
        FROM [ExternalReferrers] e
        WHERE e.[PhoneNormalized] IS NULL
          AND e.[Phone] = N''''
          AND LOWER(e.[FullName]) = LOWER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''''), N''External referrer''), 150))
        ORDER BY e.[Id]
    ) er
    WHERE rb.[ReferrerKind] = N''External''
      AND rb.[ExternalReferrerId] IS NULL;

    -- Soft-delete duplicate active ReferralBonuses per DealId so UX_ReferralBonuses_DealId succeeds cleanly.
    WITH dup_bonus AS (
        SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [DealId] ORDER BY [UpdatedAtUtc] DESC, [Id] DESC) AS rn
        FROM [ReferralBonuses]
        WHERE [IsDeleted] = 0
    )
    UPDATE rb
    SET rb.[IsDeleted] = 1, rb.[UpdatedAtUtc] = @nowUtc, rb.[UpdatedBy] = N''3nf-migration'', rb.[Version] = rb.[Version] + 1
    FROM [ReferralBonuses] rb
    INNER JOIN dup_bonus d ON d.[Id] = rb.[Id]
    WHERE d.rn > 1;

    -- 2f. Backfill CampaignFilterParcels, CampaignFilterTemperatures, AudienceFilterSet, AudienceFilterSource, and SelectedAtUtc (N-06, N-18).
    UPDATE [Campaigns]
    SET [AudienceFilterSet] = CASE WHEN LEN(LTRIM(RTRIM(ISNULL([AudienceJson], N'''')))) > 0 THEN 1 ELSE 0 END;

    UPDATE c
    SET c.[AudienceFilterSource] = CASE JSON_VALUE(c.[AudienceJson], ''$.Source'')
        WHEN N''0'' THEN N''Signboard'' WHEN N''Signboard'' THEN N''Signboard''
        WHEN N''1'' THEN N''WalkIn''    WHEN N''WalkIn''    THEN N''WalkIn''
        WHEN N''2'' THEN N''PhoneCall'' WHEN N''PhoneCall'' THEN N''PhoneCall''
        WHEN N''3'' THEN N''Facebook''  WHEN N''Facebook''  THEN N''Facebook''
        WHEN N''4'' THEN N''Referral''  WHEN N''Referral''  THEN N''Referral''
        WHEN N''5'' THEN N''Other''     WHEN N''Other''     THEN N''Other''
        WHEN N''6'' THEN N''Import''    WHEN N''Import''    THEN N''Import''
        ELSE NULL
    END
    FROM [Campaigns] c
    WHERE ISJSON(c.[AudienceJson]) = 1
      AND JSON_VALUE(c.[AudienceJson], ''$.Source'') IS NOT NULL;

    ;WITH raw_fp AS (
        SELECT DISTINCT
            c.[Id] AS CampaignId,
            TRY_CAST(j.[value] AS UNIQUEIDENTIFIER) AS ParcelId
        FROM [Campaigns] c
        CROSS APPLY OPENJSON(c.[AudienceJson], ''$.ParcelIds'') j
        WHERE ISJSON(c.[AudienceJson]) = 1
          AND JSON_QUERY(c.[AudienceJson], ''$.ParcelIds'') IS NOT NULL
    )
    INSERT INTO [CampaignFilterParcels] ([Id], [CampaignId], [ParcelId], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), fp.CampaignId, fp.ParcelId, @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM raw_fp fp
    INNER JOIN [Parcels] p ON p.[Id] = fp.ParcelId;

    ;WITH raw_ft AS (
        SELECT DISTINCT
            c.[Id] AS CampaignId,
            CASE j.[value]
                WHEN N''0'' THEN N''Cold'' WHEN N''Cold'' THEN N''Cold''
                WHEN N''1'' THEN N''Warm'' WHEN N''Warm'' THEN N''Warm''
                WHEN N''2'' THEN N''Hot''  WHEN N''Hot''  THEN N''Hot''
                ELSE NULL
            END AS Temperature
        FROM [Campaigns] c
        CROSS APPLY OPENJSON(c.[AudienceJson], ''$.Temperatures'') j
        WHERE ISJSON(c.[AudienceJson]) = 1
          AND JSON_QUERY(c.[AudienceJson], ''$.Temperatures'') IS NOT NULL
    )
    INSERT INTO [CampaignFilterTemperatures] ([Id], [CampaignId], [Temperature], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
    SELECT NEWID(), ft.CampaignId, ft.Temperature, @nowUtc, N''3nf-migration'', @nowUtc, N''3nf-migration'', 1, N''Pending'', 0
    FROM raw_ft ft
    WHERE ft.Temperature IS NOT NULL;

    UPDATE [CampaignAudience]
    SET [SelectedAtUtc] = ISNULL(NULLIF([ConsentSnapshotAtUtc], ''0001-01-01T00:00:00''), @nowUtc)
    WHERE [SelectedAtUtc] < ''2000-01-01T00:00:00'';

    -- 2g. Backfill Commissions.RecipientKind (N-12).
    UPDATE [Commissions]
    SET [RecipientKind] = CASE WHEN [RecipientStaffId] IS NULL THEN N''Company'' ELSE N''Staff'' END;

    -- 2h. Preflight FK and uniqueness integrity before adding constraints (N-15, N-19).
    UPDATE [Parcels]     SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [Parcels].[BranchId]);
    UPDATE [Contacts]    SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [Contacts].[BranchId]);
    UPDATE [Leads]       SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [Leads].[BranchId]);
    UPDATE [Deals]       SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [Deals].[BranchId]);
    UPDATE [Campaigns]   SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [Campaigns].[BranchId]);
    UPDATE [ServiceCases] SET [BranchId] = NULL WHERE [BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Branches] b WHERE b.[Id] = [ServiceCases].[BranchId]);

    UPDATE [Campaigns]   SET [SubmittedByStaffId]  = NULL WHERE [SubmittedByStaffId]  IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Staffs] s WHERE s.[Id] = [Campaigns].[SubmittedByStaffId]);
    UPDATE [Campaigns]   SET [ReviewedByStaffId]   = NULL WHERE [ReviewedByStaffId]   IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Staffs] s WHERE s.[Id] = [Campaigns].[ReviewedByStaffId]);
    UPDATE [Campaigns]   SET [MarkedSentByStaffId] = NULL WHERE [MarkedSentByStaffId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Staffs] s WHERE s.[Id] = [Campaigns].[MarkedSentByStaffId]);
    UPDATE [ServiceCases] SET [ArchivedByStaffId]  = NULL WHERE [ArchivedByStaffId]   IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Staffs] s WHERE s.[Id] = [ServiceCases].[ArchivedByStaffId]);

    WITH dup_outbox AS (
        SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [ChangeId] ORDER BY [CreatedAtUtc] ASC, [Id] ASC) AS rn
        FROM [Outbox]
    )
    UPDATE o
    SET o.[ChangeId] = NEWID()
    FROM [Outbox] o
    INNER JOIN dup_outbox d ON d.[Id] = o.[Id]
    WHERE d.rn > 1;';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Contacts] DROP CONSTRAINT [FK_Contacts_Staffs_ReferrerStaffId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [LandownerPayouts] DROP CONSTRAINT [FK_LandownerPayouts_Owners_OwnerId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DROP INDEX [IX_ReferralBonuses_DealId] ON [ReferralBonuses];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DROP INDEX [IX_LandownerPayouts_OwnerId] ON [LandownerPayouts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DROP INDEX [IX_Contacts_ReferrerStaffId] ON [Contacts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DROP INDEX [UX_CampaignAudience_Campaign_Contact_Channel] ON [CampaignAudience];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StageHistories]') AND [c].[name] = N'BranchId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [StageHistories] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [StageHistories] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Settings]') AND [c].[name] = N'BranchId');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Settings] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Settings] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'BranchId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Payments] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Parcels]') AND [c].[name] = N'Utilities');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [Parcels] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [Parcels] DROP COLUMN [Utilities];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotos]') AND [c].[name] = N'BranchId');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotos] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [ParcelPhotos] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotos]') AND [c].[name] = N'StoragePath');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotos] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [ParcelPhotos] DROP COLUMN [StoragePath];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotoData]') AND [c].[name] = N'BranchId');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotoData] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [ParcelPhotoData] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Owners]') AND [c].[name] = N'BranchId');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [Owners] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [Owners] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MessageLogs]') AND [c].[name] = N'BranchId');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [MessageLogs] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [MessageLogs] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var11 nvarchar(max);
    SELECT @var11 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LandownerPayouts]') AND [c].[name] = N'BranchId');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [LandownerPayouts] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [LandownerPayouts] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var12 nvarchar(max);
    SELECT @var12 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LandownerPayouts]') AND [c].[name] = N'OwnerId');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [LandownerPayouts] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [LandownerPayouts] DROP COLUMN [OwnerId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var13 nvarchar(max);
    SELECT @var13 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Interactions]') AND [c].[name] = N'BranchId');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [Interactions] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [Interactions] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var14 nvarchar(max);
    SELECT @var14 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DuplicateInquiries]') AND [c].[name] = N'BranchId');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [DuplicateInquiries] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [DuplicateInquiries] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var15 nvarchar(max);
    SELECT @var15 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Documents]') AND [c].[name] = N'BranchId');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [Documents] DROP CONSTRAINT ' + @var15 + ';');
    ALTER TABLE [Documents] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var16 nvarchar(max);
    SELECT @var16 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Documents]') AND [c].[name] = N'StoragePath');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [Documents] DROP CONSTRAINT ' + @var16 + ';');
    ALTER TABLE [Documents] DROP COLUMN [StoragePath];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var17 nvarchar(max);
    SELECT @var17 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DocumentData]') AND [c].[name] = N'BranchId');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [DocumentData] DROP CONSTRAINT ' + @var17 + ';');
    ALTER TABLE [DocumentData] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var18 nvarchar(max);
    SELECT @var18 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerContactId');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var18 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerContactId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var19 nvarchar(max);
    SELECT @var19 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerName');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var19 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var20 nvarchar(max);
    SELECT @var20 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerPhone');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var20 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerPhone];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var21 nvarchar(max);
    SELECT @var21 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerStaffId');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var21 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerStaffId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var22 nvarchar(max);
    SELECT @var22 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Commissions]') AND [c].[name] = N'BranchId');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [Commissions] DROP CONSTRAINT ' + @var22 + ';');
    ALTER TABLE [Commissions] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var23 nvarchar(max);
    SELECT @var23 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Commissions]') AND [c].[name] = N'RecipientRole');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [Commissions] DROP CONSTRAINT ' + @var23 + ';');
    ALTER TABLE [Commissions] DROP COLUMN [RecipientRole];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var24 nvarchar(max);
    SELECT @var24 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Campaigns]') AND [c].[name] = N'AudienceJson');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [Campaigns] DROP CONSTRAINT ' + @var24 + ';');
    ALTER TABLE [Campaigns] DROP COLUMN [AudienceJson];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var25 nvarchar(max);
    SELECT @var25 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Campaigns]') AND [c].[name] = N'RecipientCount');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [Campaigns] DROP CONSTRAINT ' + @var25 + ';');
    ALTER TABLE [Campaigns] DROP COLUMN [RecipientCount];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var26 nvarchar(max);
    SELECT @var26 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignPromotions]') AND [c].[name] = N'BranchId');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [CampaignPromotions] DROP CONSTRAINT ' + @var26 + ';');
    ALTER TABLE [CampaignPromotions] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var27 nvarchar(max);
    SELECT @var27 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'BranchId');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var27 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var28 nvarchar(max);
    SELECT @var28 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'Channel');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var28 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [Channel];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var29 nvarchar(max);
    SELECT @var29 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'ConsentSnapshotAtUtc');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var29 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [ConsentSnapshotAtUtc];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var30 nvarchar(max);
    SELECT @var30 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Branches]') AND [c].[name] = N'BranchId');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [Branches] DROP CONSTRAINT ' + @var30 + ';');
    ALTER TABLE [Branches] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    DECLARE @var31 nvarchar(max);
    SELECT @var31 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ReferralBonuses]') AND [c].[name] = N'BranchId');
    IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [ReferralBonuses] DROP CONSTRAINT ' + @var31 + ';');
    ALTER TABLE [ReferralBonuses] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_ArchivedByStaffId] ON [ServiceCases] ([ArchivedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ServiceCases_BranchId] ON [ServiceCases] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ReferralBonuses_ExternalReferrerId] ON [ReferralBonuses] ([ExternalReferrerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ReferralBonuses_ReferrerContactId] ON [ReferralBonuses] ([ReferrerContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ReferralBonuses_DealId] ON [ReferralBonuses] ([DealId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'ALTER TABLE [ReferralBonuses] ADD CONSTRAINT [CK_ReferralBonuses_ExactlyOneReferrer] CHECK (([ReferrerKind] = N''Contact'' AND [ReferrerContactId] IS NOT NULL AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([ReferrerKind] = N''Staff'' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([ReferrerKind] = N''External'' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Parcels_BranchId] ON [Parcels] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Outbox_ChangeId] ON [Outbox] ([ChangeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Leads_BranchId] ON [Leads] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'ALTER TABLE [Documents] ADD CONSTRAINT [CK_Documents_TypeMatchesTarget] CHECK (([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N''Contract'', N''DeedOfSale'', N''BuyerId'', N''Receipt'')) OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N''Title'', N''TaxDeclaration'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Deals_BranchId] ON [Deals] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Contacts_BranchId] ON [Contacts] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'ALTER TABLE [Commissions] ADD CONSTRAINT [CK_Commissions_RecipientKind] CHECK (([RecipientKind] = N''Company'' AND [RecipientStaffId] IS NULL) OR ([RecipientKind] = N''Staff'' AND [RecipientStaffId] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Campaigns_BranchId] ON [Campaigns] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Campaigns_MarkedSentByStaffId] ON [Campaigns] ([MarkedSentByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Campaigns_ReviewedByStaffId] ON [Campaigns] ([ReviewedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_Campaigns_SubmittedByStaffId] ON [Campaigns] ([SubmittedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ActionDismissals_StaffId_DismissedAtUtc] ON [ActionDismissals] ([StaffId], [DismissedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ActionDismissals_Staff_Signature] ON [ActionDismissals] ([StaffId], [Signature]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_CampaignFilterParcels_ParcelId] ON [CampaignFilterParcels] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CampaignFilterParcels_Campaign_Parcel] ON [CampaignFilterParcels] ([CampaignId], [ParcelId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CampaignFilterTemperatures_Campaign_Temperature] ON [CampaignFilterTemperatures] ([CampaignId], [Temperature]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_CommissionRuleAgentOverrides_StaffId] ON [CommissionRuleAgentOverrides] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CommissionRuleAgentOverrides_Version_Staff] ON [CommissionRuleAgentOverrides] ([RuleVersionId], [StaffId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_CommissionRuleParcelOverrides_ParcelId] ON [CommissionRuleParcelOverrides] ([ParcelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CommissionRuleParcelOverrides_Version_Parcel] ON [CommissionRuleParcelOverrides] ([RuleVersionId], [ParcelId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CommissionRuleVersions_RuleVersion] ON [CommissionRuleVersions] ([RuleVersion]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ContactReferrals_ExternalReferrerId] ON [ContactReferrals] ([ExternalReferrerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ContactReferrals_ReferrerContactId] ON [ContactReferrals] ([ReferrerContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ContactReferrals_ReferrerStaffId] ON [ContactReferrals] ([ReferrerStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ContactReferrals_ContactId] ON [ContactReferrals] ([ContactId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ExternalReferrers_PhoneNormalized] ON [ExternalReferrers] ([PhoneNormalized]) WHERE [PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    CREATE INDEX [IX_ParcelUtilities_UtilityId] ON [ParcelUtilities] ([UtilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ParcelUtilities_Parcel_Utility] ON [ParcelUtilities] ([ParcelId], [UtilityId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Utilities_Name] ON [Utilities] ([Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD CONSTRAINT [FK_Campaigns_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD CONSTRAINT [FK_Campaigns_Staffs_MarkedSentByStaffId] FOREIGN KEY ([MarkedSentByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD CONSTRAINT [FK_Campaigns_Staffs_ReviewedByStaffId] FOREIGN KEY ([ReviewedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Campaigns] ADD CONSTRAINT [FK_Campaigns_Staffs_SubmittedByStaffId] FOREIGN KEY ([SubmittedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Contacts] ADD CONSTRAINT [FK_Contacts_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Deals] ADD CONSTRAINT [FK_Deals_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Leads] ADD CONSTRAINT [FK_Leads_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [Parcels] ADD CONSTRAINT [FK_Parcels_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ReferralBonuses] ADD CONSTRAINT [FK_ReferralBonuses_Contacts_ReferrerContactId] FOREIGN KEY ([ReferrerContactId]) REFERENCES [Contacts] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ReferralBonuses] ADD CONSTRAINT [FK_ReferralBonuses_ExternalReferrers_ExternalReferrerId] FOREIGN KEY ([ExternalReferrerId]) REFERENCES [ExternalReferrers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ServiceCases] ADD CONSTRAINT [FK_ServiceCases_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    ALTER TABLE [ServiceCases] ADD CONSTRAINT [FK_ServiceCases_Staffs_ArchivedByStaffId] FOREIGN KEY ([ArchivedByStaffId]) REFERENCES [Staffs] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141029_NormalizeTenantSchema3NF'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211141029_NormalizeTenantSchema3NF', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261211150109_AddBranchCommissionSplits', N'10.0.16');
END;

COMMIT;
GO

