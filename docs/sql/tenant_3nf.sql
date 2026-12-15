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
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ReferralBonuses]') AND [c].[name] = N'ReferrerName');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [ReferralBonuses] DROP CONSTRAINT ' + @var + ';');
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
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StageHistories]') AND [c].[name] = N'BranchId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [StageHistories] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [StageHistories] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Settings]') AND [c].[name] = N'BranchId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Settings] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Settings] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'BranchId');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Payments] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Parcels]') AND [c].[name] = N'Utilities');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Parcels] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Parcels] DROP COLUMN [Utilities];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotos]') AND [c].[name] = N'BranchId');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotos] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [ParcelPhotos] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotos]') AND [c].[name] = N'StoragePath');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotos] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [ParcelPhotos] DROP COLUMN [StoragePath];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParcelPhotoData]') AND [c].[name] = N'BranchId');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [ParcelPhotoData] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [ParcelPhotoData] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Owners]') AND [c].[name] = N'BranchId');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [Owners] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [Owners] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MessageLogs]') AND [c].[name] = N'BranchId');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [MessageLogs] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [MessageLogs] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LandownerPayouts]') AND [c].[name] = N'BranchId');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [LandownerPayouts] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [LandownerPayouts] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LandownerPayouts]') AND [c].[name] = N'OwnerId');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [LandownerPayouts] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [LandownerPayouts] DROP COLUMN [OwnerId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Interactions]') AND [c].[name] = N'BranchId');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [Interactions] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [Interactions] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DuplicateInquiries]') AND [c].[name] = N'BranchId');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [DuplicateInquiries] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [DuplicateInquiries] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Documents]') AND [c].[name] = N'BranchId');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [Documents] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [Documents] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Documents]') AND [c].[name] = N'StoragePath');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [Documents] DROP CONSTRAINT ' + @var15 + ';');
    ALTER TABLE [Documents] DROP COLUMN [StoragePath];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DocumentData]') AND [c].[name] = N'BranchId');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [DocumentData] DROP CONSTRAINT ' + @var16 + ';');
    ALTER TABLE [DocumentData] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerContactId');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var17 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerContactId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerName');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var18 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerName];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerPhone');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var19 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerPhone];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Contacts]') AND [c].[name] = N'ReferrerStaffId');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [Contacts] DROP CONSTRAINT ' + @var20 + ';');
    ALTER TABLE [Contacts] DROP COLUMN [ReferrerStaffId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Commissions]') AND [c].[name] = N'BranchId');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [Commissions] DROP CONSTRAINT ' + @var21 + ';');
    ALTER TABLE [Commissions] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Commissions]') AND [c].[name] = N'RecipientRole');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [Commissions] DROP CONSTRAINT ' + @var22 + ';');
    ALTER TABLE [Commissions] DROP COLUMN [RecipientRole];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Campaigns]') AND [c].[name] = N'AudienceJson');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [Campaigns] DROP CONSTRAINT ' + @var23 + ';');
    ALTER TABLE [Campaigns] DROP COLUMN [AudienceJson];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Campaigns]') AND [c].[name] = N'RecipientCount');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [Campaigns] DROP CONSTRAINT ' + @var24 + ';');
    ALTER TABLE [Campaigns] DROP COLUMN [RecipientCount];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignPromotions]') AND [c].[name] = N'BranchId');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [CampaignPromotions] DROP CONSTRAINT ' + @var25 + ';');
    ALTER TABLE [CampaignPromotions] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'BranchId');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var26 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'Channel');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var27 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [Channel];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CampaignAudience]') AND [c].[name] = N'ConsentSnapshotAtUtc');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [CampaignAudience] DROP CONSTRAINT ' + @var28 + ';');
    ALTER TABLE [CampaignAudience] DROP COLUMN [ConsentSnapshotAtUtc];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Branches]') AND [c].[name] = N'BranchId');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [Branches] DROP CONSTRAINT ' + @var29 + ';');
    ALTER TABLE [Branches] DROP COLUMN [BranchId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ReferralBonuses]') AND [c].[name] = N'BranchId');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [ReferralBonuses] DROP CONSTRAINT ' + @var30 + ';');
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
    VALUES (N'20261211141029_NormalizeTenantSchema3NF', N'10.0.15');
END;

COMMIT;
GO

