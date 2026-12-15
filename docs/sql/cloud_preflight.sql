/*
 * WayPlot cloud upgrade - PREFLIGHT (read only)
 *
 * Run this on EACH tenant database BEFORE docs/sql/cloud_tenant_upgrade.sql.
 * Nothing here writes. Every check must come back empty or zero before you run the upgrade.
 *
 * RUN EACH SECTION SEPARATELY. If a column does not exist yet, only that section fails, and the
 * failure is itself an answer (see T2, drift).
 *
 * WHAT THE UPGRADE DOES, AND WHY THE DATA MATTERS
 * SECTION 9 IS FOR THE MASTER DATABASE. Run it before docs/sql/cloud_master_upgrade.sql. It lists
 * the statements in the three Master migrations that read existing rows: unique indexes, foreign
 * keys, backfills and dropped columns.
 *
 * The tenant script is the idempotent form of all 20 tenant migrations. Three of them look at
 * existing rows:
 *   - 20261211034814_CampaignRedesign  backfills CampaignAudience consent columns and soft-deletes
 *                                      duplicate (CampaignId, ContactId) rows.
 *   - 20261211141029_NormalizeTenantSchema3NF
 *                                      the big one: creates 10 tables, backfills them from
 *                                      Settings JSON and Campaigns.AudienceJson, then drops 30
 *                                      legacy columns and adds unique indexes and CHECK
 *                                      constraints over existing data.
 *   - 20261211150109_AddBranchCommissionSplits
 *                                      creates one new table and reads no existing data.
 *
 * A CHECK constraint or a unique index that meets one bad row stops that migration, and the whole
 * migration rolls back. That is safe - no half state - but the upgrade does not finish. That is
 * what these checks are for.
 *
 * The 3NF migration is the one that failed on Tenant B. Its cause was two Campaigns rows with an
 * empty AudienceJson, which no ISJSON guard can protect. See section 3.
 */


/* ==================================================================== */
/* SECTION 0 - WHERE IS THIS DATABASE NOW?                              */
/* ==================================================================== */
/* Meaning: how many migrations are already applied, and is the history table even there.
   Expected: the count tells you how much work is left. 0 or "no table" means a brand new
             database, and the upgrade script creates everything.
   Fix: none. This is orientation only.                                                    */
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
    SELECT N'no history table: this is an empty database' AS State;
ELSE
BEGIN
    SELECT COUNT(*) AS Applied, MAX([MigrationId]) AS LastApplied FROM [__EFMigrationsHistory];
    SELECT [MigrationId] FROM [__EFMigrationsHistory] ORDER BY [MigrationId];
END


/* ==================================================================== */
/* SECTION 1 - CAMPAIGNS.AUDIENCEJSON                                   */
/* ==================================================================== */
/* C1. Empty or whitespace AudienceJson. THIS IS FATAL.
   Meaning: the 3NF migration calls JSON_VALUE and OPENJSON on this column and guards them with
            ISJSON(...) = 1. SQL Server may evaluate the JSON call before the guard, and
            JSON_VALUE('') throws Msg 13609 "JSON text is not properly formatted". The migration
            then fails and rolls back entirely. This is exactly what stopped Tenant B.
   Expected: zero rows.
   Fix: section 3 (the two-step repair). The column is NOT NULL, so it cannot simply be set to NULL.
        Department of "why": LEN('') = 0, so the migration reads it as "no filter chosen".         */
SELECT Id, [Channel], [Status], LEN([AudienceJson]) AS Len, [UpdatedBy], [UpdatedAtUtc]
FROM dbo.[Campaigns]
WHERE [AudienceJson] IS NOT NULL
  AND LTRIM(RTRIM([AudienceJson])) = N'';

/* C2. AudienceJson that is not valid JSON. FATAL, same reason.
   Meaning: anything that is not JSON makes the same JSON calls throw. Note that the empty string
            in C1 also shows here, so run C1 first to tell the two apart.
   Expected: zero rows.
   Fix: for each row, restore the filter as valid JSON, or set it to N'{}' and then apply the
        second half of section 3 so the flag stays "not chosen". Do not guess a filter.           */
SELECT Id, [Channel], [Status], LEN([AudienceJson]) AS Len, LEFT([AudienceJson], 200) AS Head
FROM dbo.[Campaigns]
WHERE [AudienceJson] IS NOT NULL
  AND ISJSON([AudienceJson]) = 0;

/* C3. Parcel ids inside AudienceJson that no longer exist. NOT FATAL, but silent data loss.
   Meaning: the migration joins the parsed ids to Parcels, so a missing id is dropped without a
            word. The campaign keeps working with a smaller filter.
   Expected: zero rows. Any row here is a filter that will shrink after the upgrade.
   Fix: report it to the owner of the workspace. Do not invent a parcel.                         */
SELECT c.Id AS CampaignId, c.[Status], j.[value] AS MissingParcelId
FROM dbo.[Campaigns] c
CROSS APPLY OPENJSON(c.[AudienceJson], '$.ParcelIds') j
WHERE ISJSON(c.[AudienceJson]) = 1
  AND TRY_CAST(j.[value] AS UNIQUEIDENTIFIER) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.[Parcels] p WHERE p.[Id] = TRY_CAST(j.[value] AS UNIQUEIDENTIFIER));


/* ==================================================================== */
/* SECTION 2 - DOCUMENTS AGAINST CK_Documents_TypeMatchesTarget         */
/* ==================================================================== */
/* C4. Documents that break the new CHECK constraint. FATAL.
   Meaning: 3NF adds CK_Documents_TypeMatchesTarget to the existing table. The rule is: a deal
            document may only be Contract, DeedOfSale, BuyerId or Receipt, and a parcel document
            may only be Title or TaxDeclaration. A row with both links, with neither link, or with
            the wrong type for its link, makes ALTER TABLE ADD CONSTRAINT fail.
   Expected: zero rows.
   Fix: keep the link the document really has. If a row has both ids, decide which one owns it and
        clear the other. If a row has neither, it cannot satisfy the rule and needs a human decision.
        Never delete the row.                                                                     */
SELECT Id, [Type], [DealId], [ParcelId], [IsDeleted]
FROM dbo.[Documents]
WHERE NOT (
        ([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt'))
     OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))
      );


/* ==================================================================== */
/* SECTION 3 - EMPTY AudienceJson: THE TWO-STEP REPAIR (COMMENTED)      */
/* ==================================================================== */
/* Use this only when C1 returned rows. Record the ids from C1 first: after the migration the
   AudienceJson column is gone, so the ids cannot be found again from the data.
 *
   The statements below are copied exactly from docs/sql/tenant_b_repair.sql, which was run on
   Tenant B. The two ids in the second statement are the Tenant B rows. Replace them with the ids
   your C1 returned. The file is idempotent: step 1 only matches rows that are still empty, and
   step 2 only matches the listed ids while the flag is 1 and no filter row exists.

   WHY IT TAKES TWO STEPS
   Campaigns.AudienceJson is nvarchar(2000) NOT NULL, so NULL is refused (Msg 515). The migration
   derives the flag as LEN(LTRIM(RTRIM(ISNULL(AudienceJson, N'')))) > 0, so N'{}' makes
   AudienceFilterSet = 1, where the empty string meant 0. That flag is not cosmetic:
   CampaignService refuses to submit a draft when it is false, and an empty filter otherwise means
   "everyone". So the flag must be put back to 0 after the migration.

   STEP 1 - BEFORE the tenant script. Empty or whitespace value becomes N'{}'.
*/

-- SELECT Id, [Channel], [Status], LEN([AudienceJson]) AS Len, [UpdatedBy]
-- FROM dbo.[Campaigns]
-- WHERE [AudienceJson] IS NOT NULL
--   AND LTRIM(RTRIM([AudienceJson])) = N'';
--
-- UPDATE dbo.[Campaigns]
-- SET [AudienceJson] = N'{}',
--     [UpdatedBy] = N'cloud-upgrade',
--     [UpdatedAtUtc] = SYSUTCDATETIME(),
--     [Version] = [Version] + 1
-- WHERE [AudienceJson] IS NOT NULL
--   AND LTRIM(RTRIM([AudienceJson])) = N'';

/*
   STEP 2 - AFTER the tenant script has run and __EFMigrationsHistory shows 20 rows.
   Replace the two ids with the ones your C1 returned.
*/

-- SELECT c.Id, c.[Channel], c.[Status], c.[AudienceFilterSet], c.[AudienceFilterSource],
--        (SELECT COUNT(*) FROM dbo.[CampaignFilterParcels] p WHERE p.[CampaignId] = c.[Id] AND p.[IsDeleted] = 0) AS FilterParcels,
--        (SELECT COUNT(*) FROM dbo.[CampaignFilterTemperatures] t WHERE t.[CampaignId] = c.[Id] AND t.[IsDeleted] = 0) AS FilterTemperatures
-- FROM dbo.[Campaigns] c
-- WHERE c.[Id] IN ('89B706CD-C3C7-42CC-B433-75EB1486AD1B', '9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32')
--   AND c.[AudienceFilterSet] = 1;
--
-- UPDATE c
-- SET c.[AudienceFilterSet] = 0,
--     c.[AudienceFilterSource] = NULL,
--     c.[UpdatedBy] = N'cloud-upgrade',
--     c.[UpdatedAtUtc] = SYSUTCDATETIME(),
--     c.[Version] = c.[Version] + 1
-- FROM dbo.[Campaigns] c
-- WHERE c.[Id] IN ('89B706CD-C3C7-42CC-B433-75EB1486AD1B', '9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32')
--   AND c.[AudienceFilterSet] = 1
--   AND NOT EXISTS (SELECT 1 FROM dbo.[CampaignFilterParcels] p WHERE p.[CampaignId] = c.[Id] AND p.[IsDeleted] = 0)
--   AND NOT EXISTS (SELECT 1 FROM dbo.[CampaignFilterTemperatures] t WHERE t.[CampaignId] = c.[Id] AND t.[IsDeleted] = 0);


/* ==================================================================== */
/* SECTION 4 - DUPLICATES THE NEW UNIQUE INDEXES WILL SEE               */
/* ==================================================================== */
/* C5. Contacts that point at a referrer which does not exist, or at themselves.
   Meaning: the 3NF backfill only copies a contact referral when the referrer row exists and is not
            the same contact. The others fall through to "external referrer", so the contact keeps a
            referrer name but loses the link.
   Expected: zero rows.
   Fix: report them. A self-referral is meaningless and can be cleared; a missing referrer is a
        deleted contact, and the name snapshot is what remains.                                    */
SELECT c.Id, c.[ReferrerContactId], c.[ReferrerStaffId], c.[ReferrerName]
FROM dbo.[Contacts] c
WHERE (c.[ReferrerContactId] IS NOT NULL
       AND (c.[ReferrerContactId] = c.[Id]
            OR NOT EXISTS (SELECT 1 FROM dbo.[Contacts] rc WHERE rc.[Id] = c.[ReferrerContactId])))
   OR (c.[ReferrerStaffId] IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.[Staffs] s WHERE s.[Id] = c.[ReferrerStaffId]));

/* C6. Contacts whose referrer phone normalizes to the same number. NOT FATAL, but a merge risk.
   Meaning: the backfill turns a referrer name plus phone into one ExternalReferrers row, deduped by
            normalized phone. Two different people who share a number become one referrer, and the
            unique index UX_ExternalReferrers_PhoneNormalized is built on that deduped set.
            The rule the migration uses: drop spaces, dashes and brackets, then require 11 digits
            starting with 09.
   Expected: zero rows.
   Fix: report each group. If two rows are the same person under two spellings, nothing to do. If
        they are different people, correct one phone number before the upgrade.                    */
WITH normalized AS (
    SELECT c.Id,
           LEFT(LTRIM(RTRIM(c.[ReferrerName])), 150) AS ReferrerName,
           CASE
               WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')) = 11
                AND REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'') LIKE N'09[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'
               THEN REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')
               ELSE NULL
           END AS PhoneNormalized
    FROM dbo.[Contacts] c
    WHERE LEN(LTRIM(RTRIM(ISNULL(c.[ReferrerName], N'')))) > 0
)
SELECT PhoneNormalized, COUNT(*) AS Contacts, MIN(ReferrerName) AS OneName, MAX(ReferrerName) AS OtherName
FROM normalized
WHERE PhoneNormalized IS NOT NULL
GROUP BY PhoneNormalized
HAVING COUNT(*) > 1;

/* C7. Duplicate active CampaignAudience rows for one (CampaignId, ContactId).
   Meaning: CampaignRedesign soft-deletes all but the newest row, then creates
            UX_CampaignAudience_Campaign_Contact. Not fatal, but rows get IsDeleted = 1.
   Expected: zero rows. Any row here will be soft-deleted by the upgrade.
   Fix: none. Report the count so the owner knows.                                                */
SELECT [CampaignId], [ContactId], COUNT(*) AS Rows
FROM dbo.[CampaignAudience]
WHERE [IsDeleted] = 0
GROUP BY [CampaignId], [ContactId]
HAVING COUNT(*) > 1;

/* C8. Duplicate active ReferralBonuses for one DealId.
   Meaning: 3NF soft-deletes all but the newest per DealId, then creates UX_ReferralBonuses_DealId.
            Not fatal, but a payout row becomes IsDeleted = 1.
   Expected: zero rows. Any row here will be soft-deleted by the upgrade.
   Fix: none, but tell the owner which deals are affected.                                        */
SELECT [DealId], COUNT(*) AS Rows
FROM dbo.[ReferralBonuses]
WHERE [IsDeleted] = 0
GROUP BY [DealId]
HAVING COUNT(*) > 1;

/* C9. Duplicate Outbox.ChangeId.
   Meaning: 3NF gives every duplicate but one a new ChangeId, then creates UX_Outbox_ChangeId.
            Not fatal.
   Expected: zero rows.
   Fix: none. Report the count.                                                                   */
SELECT [ChangeId], COUNT(*) AS Rows
FROM dbo.[Outbox]
GROUP BY [ChangeId]
HAVING COUNT(*) > 1;


/* ==================================================================== */
/* SECTION 5 - REFERENCES THE UPGRADE NULLS OR ADDS FKs TO             */
/* ==================================================================== */
/* C10. BranchId on a root table that points at a branch which does not exist. NOT FATAL.
   Meaning: 3NF sets these to NULL before it adds FK_*_Branches_BranchId. Not fatal, but the row
            silently loses its branch.
   Expected: zero rows.
   Fix: report them. Recreate the branch or set the row to the right one before the upgrade.       */
SELECT N'Parcels' AS TableName, p.Id, p.[BranchId] FROM dbo.[Parcels] p
    WHERE p.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = p.[BranchId])
UNION ALL
SELECT N'Contacts', c.Id, c.[BranchId] FROM dbo.[Contacts] c
    WHERE c.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = c.[BranchId])
UNION ALL
SELECT N'Leads', l.Id, l.[BranchId] FROM dbo.[Leads] l
    WHERE l.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = l.[BranchId])
UNION ALL
SELECT N'Deals', d.Id, d.[BranchId] FROM dbo.[Deals] d
    WHERE d.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = d.[BranchId])
UNION ALL
SELECT N'Campaigns', c.Id, c.[BranchId] FROM dbo.[Campaigns] c
    WHERE c.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = c.[BranchId])
UNION ALL
SELECT N'ServiceCases', s.Id, s.[BranchId] FROM dbo.[ServiceCases] s
    WHERE s.[BranchId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Branches] b WHERE b.[Id] = s.[BranchId]);

/* C11. Staff ids on Campaigns and ServiceCases that point at no staff row. NOT FATAL.
   Meaning: 3NF sets them to NULL before it adds the FKs. The campaign loses its "submitted by" or
            "reviewed by" record.
   Expected: zero rows.
   Fix: report them.                                                                              */
SELECT N'Campaigns.SubmittedByStaffId' AS Column, c.Id, c.[SubmittedByStaffId] AS StaffId FROM dbo.[Campaigns] c
    WHERE c.[SubmittedByStaffId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Staffs] s WHERE s.[Id] = c.[SubmittedByStaffId])
UNION ALL
SELECT N'Campaigns.ReviewedByStaffId', c.Id, c.[ReviewedByStaffId] FROM dbo.[Campaigns] c
    WHERE c.[ReviewedByStaffId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Staffs] s WHERE s.[Id] = c.[ReviewedByStaffId])
UNION ALL
SELECT N'Campaigns.MarkedSentByStaffId', c.Id, c.[MarkedSentByStaffId] FROM dbo.[Campaigns] c
    WHERE c.[MarkedSentByStaffId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Staffs] s WHERE s.[Id] = c.[MarkedSentByStaffId])
UNION ALL
SELECT N'ServiceCases.ArchivedByStaffId', x.Id, x.[ArchivedByStaffId] FROM dbo.[ServiceCases] x
    WHERE x.[ArchivedByStaffId] IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.[Staffs] s WHERE s.[Id] = x.[ArchivedByStaffId]);


/* ==================================================================== */
/* SECTION 6 - SETTINGS JSON THAT THE UPGRADE READS                     */
/* ==================================================================== */
/* C12. Settings rows the 3NF migration parses. NOT FATAL (they are guarded), but a bad value is
        skipped and its history is lost when the row is soft-deleted.
   Meaning: 'action-dismissals.v1' becomes the ActionDismissals table, and 'deals.commission-rules'
            becomes CommissionRuleVersions plus its override junctions.
   Expected: zero rows.
   Fix: correct the JSON before the upgrade, or accept that this settings row is not carried over.  */
SELECT [Key], LEN([Value]) AS Len, LEFT(CAST([Value] AS nvarchar(400)), 200) AS Head
FROM dbo.[Settings]
WHERE [Key] IN (N'action-dismissals.v1', N'deals.commission-rules')
  AND (ISJSON([Value]) = 0 OR [Value] IS NULL);


/* ==================================================================== */
/* SECTION 7 - DRIFT: THINGS THE UPGRADE EXPECTS TO FIND                */
/* ==================================================================== */
/* T1. Columns that the migrations drop, alter, or put an index on, but that do not exist here.
   Meaning: a DROP COLUMN, ALTER COLUMN or CREATE INDEX for a missing column fails and rolls the
            whole migration back, no matter what the data says. It means this database's schema and
            its history table disagree.
   Expected: zero rows.
   Fix: STOP. Do not repair by hand. Report the list and the migration history of that database.    */
WITH expected (TableName, ColumnName, Why) AS (
    SELECT * FROM (VALUES
        (N'StageHistories', N'BranchId', N'dropped'),
        (N'Settings', N'BranchId', N'dropped'),
        (N'Payments', N'BranchId', N'dropped'),
        (N'Parcels', N'Utilities', N'dropped'),
        (N'ParcelPhotos', N'BranchId', N'dropped'),
        (N'ParcelPhotos', N'StoragePath', N'dropped'),
        (N'ParcelPhotoData', N'BranchId', N'dropped'),
        (N'Owners', N'BranchId', N'dropped'),
        (N'MessageLogs', N'BranchId', N'dropped'),
        (N'LandownerPayouts', N'BranchId', N'dropped'),
        (N'LandownerPayouts', N'OwnerId', N'dropped'),
        (N'Interactions', N'BranchId', N'dropped'),
        (N'DuplicateInquiries', N'BranchId', N'dropped'),
        (N'Documents', N'BranchId', N'dropped'),
        (N'Documents', N'StoragePath', N'dropped'),
        (N'DocumentData', N'BranchId', N'dropped'),
        (N'Contacts', N'ReferrerContactId', N'dropped'),
        (N'Contacts', N'ReferrerName', N'dropped'),
        (N'Contacts', N'ReferrerPhone', N'dropped'),
        (N'Contacts', N'ReferrerStaffId', N'dropped'),
        (N'Contacts', N'BranchId', N'FK added'),
        (N'Commissions', N'BranchId', N'dropped'),
        (N'Commissions', N'RecipientRole', N'dropped'),
        (N'Campaigns', N'AudienceJson', N'dropped'),
        (N'Campaigns', N'RecipientCount', N'dropped'),
        (N'Campaigns', N'BranchId', N'FK added'),
        (N'CampaignPromotions', N'BranchId', N'dropped'),
        (N'CampaignAudience', N'BranchId', N'dropped'),
        (N'CampaignAudience', N'Channel', N'dropped'),
        (N'CampaignAudience', N'ConsentSnapshotAtUtc', N'dropped'),
        (N'Branches', N'BranchId', N'dropped'),
        (N'ReferralBonuses', N'BranchId', N'dropped'),
        (N'ReferralBonuses', N'ReferrerName', N'altered to nvarchar(150)'),
        (N'ReferralBonuses', N'ReferrerContactId', N'FK added'),
        (N'Parcels', N'BranchId', N'FK added'),
        (N'Leads', N'BranchId', N'FK added'),
        (N'Deals', N'BranchId', N'FK added'),
        (N'ServiceCases', N'BranchId', N'FK added'),
        (N'Campaigns', N'BaselineSnapshot', N'exists'),          -- only meaningful if CampaignRedesign already ran
        (N'CampaignAudience', N'SelectedAtUtc', N'exists')       -- same
    ) v(TableName, ColumnName, Why)
)
SELECT e.TableName, e.ColumnName, e.Why
FROM expected e
WHERE OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName)) IS NOT NULL
  AND NOT EXISTS (
        SELECT 1 FROM sys.columns c
        WHERE c.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName))
          AND c.name = e.ColumnName)
ORDER BY e.TableName, e.ColumnName;

/* T2. Indexes and foreign keys that the migrations drop and therefore expect to exist.
   Meaning: a DROP INDEX or DROP CONSTRAINT for a name that is not there fails and rolls the
            migration back.
   Expected: zero rows.
   Fix: STOP and report. This is drift, not data.                                                 */
WITH expectedIndexes (IndexName, TableName) AS (
    SELECT * FROM (VALUES
        (N'UX_CampaignAudience_Campaign_Contact_Channel', N'CampaignAudience'),
        (N'IX_ReferralBonuses_DealId', N'ReferralBonuses'),
        (N'IX_LandownerPayouts_OwnerId', N'LandownerPayouts'),
        (N'IX_Contacts_ReferrerStaffId', N'Contacts')
    ) v(IndexName, TableName)
)
SELECT N'index' AS Kind, e.IndexName AS Name, e.TableName
FROM expectedIndexes e
WHERE NOT EXISTS (
        SELECT 1 FROM sys.indexes i
        WHERE i.name = e.IndexName
          AND i.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName)));

WITH expectedForeignKeys (ConstraintName, TableName) AS (
    SELECT * FROM (VALUES
        (N'FK_Contacts_Staffs_ReferrerStaffId', N'Contacts'),
        (N'FK_LandownerPayouts_Owners_OwnerId', N'LandownerPayouts')
    ) v(ConstraintName, TableName)
)
SELECT N'foreign key' AS Kind, e.ConstraintName AS Name, e.TableName
FROM expectedForeignKeys e
WHERE NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys f
        WHERE f.name = e.ConstraintName
          AND f.parent_object_id = OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName)));


/* ==================================================================== */
/* SECTION 8 - MASTER: WHICH TIER IS THIS WORKSPACE, AND IS IT OPEN?    */
/* ==================================================================== */
/* Run this on the Master database, not the tenant database.
   Meaning: TenantMigrator reads Tenant.Status and the current Subscription. A Suspended tenant is
            skipped by the migrator, and a non-Active tenant shows the read-only banner even after a
            successful upgrade. Tenants A and C are Tier C/A; Tenant B is Tier B and has no branch
            screen.
   Expected: the tenant row you are upgrading, with the plan tier you expect.
   Fix: none here. Do not edit Master by hand.                                                    */
-- SELECT t.Name, t.Status, t.SchemaVersion, t.DatabaseName, p.Tier, p.Name AS PlanName,
--        s.Status AS SubStatus, s.ExpiresAtUtc
-- FROM dbo.Tenants t
-- LEFT JOIN dbo.Subscriptions s ON s.TenantId = t.Id
-- LEFT JOIN dbo.Plans p ON p.Id = s.PlanId
-- ORDER BY t.Name;


/* ==================================================================== */
/* SECTION 9 - MASTER: DATA THE THREE MASTER MIGRATIONS READ            */
/* ==================================================================== */
/* Run this on the MASTER database, before docs/sql/cloud_master_upgrade.sql.

   THE THREE MASTER MIGRATIONS AND WHAT THEY READ
   1. 20261116101907_Init_Master          No data-dependent statement. It only creates tables,
                                          indexes and foreign keys, so it reads no row. Its unique
                                          indexes (RoleNameIndex, UserNameIndex,
                                          IX_Tenants_DatabaseName) are built on empty tables. They
                                          can only fail on a database that already has these
                                          tables with no history row, and that is drift. M1 covers
                                          that one case.
   2. 20261211063649_AddTenantRegistrations Two data-dependent statements, both unique indexes on
                                          tables that already have rows:
                                            - UX_Subscriptions_OneActivePerTenant  -> M3
                                            - IX_Plans_Name                        -> M2
                                          Its new table TenantRegistrations is created empty, and
                                          its foreign key to Plans is part of that CREATE TABLE,
                                          so it reads no row.
   3. 20261211141025_NormalizeMasterSchema The data-dependent one. Six backfills or clean-ups
                                          that change rows, three objects and three columns that
                                          it drops, and three keys that it adds:
                                            - insert a Subscription for a tenant with none -> M4, M5
                                            - move tenant suspension onto a Subscription  -> M6
                                            - lower-case and trim Pending emails           -> M8
                                            - demote duplicate Pending registrations       -> M8
                                            - clear duplicate TenantId links                -> M9
                                            - clear dangling ReviewedByUserId              -> M10
                                            - drop FK_Tenants_Plans_PlanId, IX_Tenants_PlanId,
                                              IX_TenantRegistrations_TenantId               -> M12
                                            - drop Tenants.PlanId, Tenants.ExpiresAtUtc,
                                              AspNetUsers.BranchId                          -> M11, M12
                                            - add UX_TenantRegistrations_PendingEmail,
                                              UX_TenantRegistrations_TenantId,
                                              FK_TenantRegistrations_AspNetUsers_ReviewedByUserId
                                                                                            -> M8, M9, M10

   One bad row stops the migration and rolls it back. Nothing is half done. But the Master upgrade
   does not finish, and the tenant upgrade does not help. So read every result below.

   IF THE HISTORY TABLE ALREADY HAS ALL THREE MIGRATIONS, the script does nothing. Run M0 to see
   that. The other checks then tell you the state of the data, and a non-zero result is history,
   not a fault.                                                                                  */

/* M0. Orientation. Which Master migrations are applied.
   Meaning: three rows means the Master database is current and the Master script will do nothing.
            A missing row means the script will run that migration.
   Expected: no fix either way. This is orientation only.                                       */
IF OBJECT_ID(N'dbo.[__EFMigrationsHistory]') IS NULL
    SELECT N'M0: no history table. This Master database is empty, and the script creates all three.' AS Note;
ELSE
BEGIN
    SELECT [MigrationId] FROM dbo.[__EFMigrationsHistory] ORDER BY [MigrationId];
    SELECT COUNT(*) AS Applied, MAX([MigrationId]) AS LastApplied FROM dbo.[__EFMigrationsHistory];
END

/* M1. Init_Master only: duplicate values for its three unique indexes. FATAL, but only on a
        database that already has the tables without a history row.
   Meaning: IX_Tenants_DatabaseName has no filter, so two Tenants rows with the same DatabaseName
            stop CreateIndex. The two Identity indexes are filtered on IS NOT NULL, and they
            compare case-insensitively, so 'Admin' and 'admin' count as one value.
   Expected: zero rows in all three results.
   Fix: STOP and report. This is drift, not normal data, because a normal database got these
        indexes when it was empty.                                                              */
IF OBJECT_ID(N'dbo.Tenants') IS NULL
    SELECT N'M1: no Tenants table. Nothing to check.' AS Note;
ELSE
    SELECT N'Tenants.DatabaseName' AS [Object], [DatabaseName] AS [Value], COUNT(*) AS Rows
    FROM dbo.Tenants GROUP BY [DatabaseName] HAVING COUNT(*) > 1;

IF OBJECT_ID(N'dbo.AspNetUsers') IS NULL
    SELECT N'M1: no AspNetUsers table. Nothing to check.' AS Note;
ELSE
    SELECT N'AspNetUsers.NormalizedUserName' AS [Object], [NormalizedUserName] AS [Value], COUNT(*) AS Rows
    FROM dbo.AspNetUsers WHERE [NormalizedUserName] IS NOT NULL
    GROUP BY [NormalizedUserName] HAVING COUNT(*) > 1;

IF OBJECT_ID(N'dbo.AspNetRoles') IS NULL
    SELECT N'M1: no AspNetRoles table. Nothing to check.' AS Note;
ELSE
    SELECT N'AspNetRoles.NormalizedName' AS [Object], [NormalizedName] AS [Value], COUNT(*) AS Rows
    FROM dbo.AspNetRoles WHERE [NormalizedName] IS NOT NULL
    GROUP BY [NormalizedName] HAVING COUNT(*) > 1;

/* M2. AddTenantRegistrations: duplicate Plans.Name. FATAL.
   Meaning: IX_Plans_Name is unique and has no filter, so two plans with the same name stop
            CreateIndex. The compare is case-insensitive, so 'Tier A' and 'tier a' collide.
            The seeder writes three plans named 'Tier A', 'Tier B', 'Tier C' only when the table
            is empty, so a second set of plans is the usual cause.
   Expected: zero rows.
   Fix: give each plan a different name. Do not delete a plan that a Subscription points at.      */
IF OBJECT_ID(N'dbo.Plans') IS NULL
    SELECT N'M2: no Plans table. Nothing to check.' AS Note;
ELSE
    SELECT [Name], COUNT(*) AS Rows FROM dbo.Plans GROUP BY [Name] HAVING COUNT(*) > 1;

/* M3. AddTenantRegistrations: two Active Subscriptions for one tenant. FATAL.
   Meaning: UX_Subscriptions_OneActivePerTenant is unique with the filter Status = N'Active'.
            One tenant with two Active rows stops CreateIndex.
   Expected: zero rows.
   Fix: close the older row as 'Replaced' and keep the newest Active row. Never delete a
        Subscription row: the history is the point of the table.                                 */
IF OBJECT_ID(N'dbo.Subscriptions') IS NULL
    SELECT N'M3: no Subscriptions table. Nothing to check.' AS Note;
ELSE
    SELECT [TenantId], COUNT(*) AS ActiveRows, MIN([StartsAtUtc]) AS Oldest, MAX([StartsAtUtc]) AS Newest
    FROM dbo.Subscriptions WHERE [Status] = N'Active'
    GROUP BY [TenantId] HAVING COUNT(*) > 1;

/* M4. NormalizeMasterSchema backfill: tenants in Active or Suspended with no Subscription row.
     NOT FATAL. The migration creates one for each.
   Meaning: the migration inserts a Subscription with Status Active (or Suspended),
            StartsAtUtc = Tenants.CreatedAtUtc, ExpiresAtUtc = Tenants.ExpiresAtUtc, or one year
            after CreatedAtUtc when that is NULL, and PaymentReference = 'MIGRATED'. The tenant
            keeps working, but its billing start and paid period are a guess.
   Expected: zero rows.
   Fix: report each row. If the real start date or expiry is known, insert the Subscription by hand
        before the script, and M4 returns no row for that tenant.                               */
IF OBJECT_ID(N'dbo.Tenants') IS NULL OR OBJECT_ID(N'dbo.Subscriptions') IS NULL
    SELECT N'M4: no Tenants or Subscriptions table. Nothing to check.' AS Note;
ELSE
    SELECT t.[Id], t.[Name], t.[Status], t.[CreatedAtUtc]
    FROM dbo.Tenants t
    WHERE t.[Status] IN (N'Active', N'Suspended')
      AND NOT EXISTS (SELECT 1 FROM dbo.Subscriptions s WHERE s.[TenantId] = t.[Id]);

/* M5. The M4 backfill will break the Subscriptions to Plans foreign key. FATAL.
   Meaning: the insert copies Tenants.PlanId into Subscriptions.PlanId, and
            FK_Subscriptions_Plans_PlanId needs that plan to exist. A tenant with no Subscription
            and a PlanId that is not in Plans (or the all-zero Guid) makes the insert fail with
            Ms 547, and the whole migration rolls back.
   Expected: zero rows.
   Fix: point the tenant at a real plan first. This is the only fatal row of the backfill.          */
IF COL_LENGTH(N'dbo.Tenants', N'PlanId') IS NULL
    SELECT N'M5: Tenants.PlanId is gone, so the backfill has run. Nothing to check.' AS Note;
ELSE
    EXEC sp_executesql N'
        SELECT t.[Id], t.[Name], t.[Status], t.[PlanId]
        FROM dbo.Tenants t
        WHERE t.[Status] IN (N''Active'', N''Suspended'')
          AND NOT EXISTS (SELECT 1 FROM dbo.Subscriptions s WHERE s.[TenantId] = t.[Id])
          AND NOT EXISTS (SELECT 1 FROM dbo.Plans p WHERE p.[Id] = t.[PlanId]);';

/* M6. NormalizeMasterSchema backfill: tenants with Status = Suspended. NOT FATAL, but changes rows.
   Meaning: the migration moves the suspension onto the newest non-Replaced Subscription of the
            (Status Suspended, reason 'Migrated from tenant suspension.' when it was empty), then
            sets Tenants.Status = Active. The workspace stays read-only, because the read-only rule
            also looks at the Subscription status.
   Expected: zero rows on a normal estate.
   Fix: none. This is the intended M-01 change. Report the rows so the owner knows the tenant
        status changes.                                                                          */
IF OBJECT_ID(N'dbo.Tenants') IS NULL
    SELECT N'M6: no Tenants table. Nothing to check.' AS Note;
ELSE
    SELECT [Id], [Name], [CreatedAtUtc] FROM dbo.Tenants WHERE [Status] = N'Suspended';

/* M7. Active tenants whose Subscriptions are all closed, so none is Active. NOT FATAL.
   Meaning: the backfill skips a tenant that has any Subscription row. A tenant whose rows are all
            Replaced, Expired or Suspended gets no Active row, so the plan tier and the expiry come
            from a closed row. An Expired or Suspended row makes the workspace read-only.
   Expected: zero rows.
   Fix: open a new Active Subscription for that tenant before the script, or accept the report and
        let the platform admin renew it after the upgrade.                                        */
IF OBJECT_ID(N'dbo.Subscriptions') IS NULL
    SELECT N'M7: no Subscriptions table. Nothing to check.' AS Note;
ELSE
    SELECT t.[Id], t.[Name], t.[Status] AS TenantStatus,
           x.[Status] AS NewestStatus, x.[ExpiresAtUtc] AS NewestExpiresAtUtc
    FROM dbo.Tenants t
    CROSS APPLY (SELECT TOP 1 s.[Status], s.[ExpiresAtUtc]
                 FROM dbo.Subscriptions s
                 WHERE s.[TenantId] = t.[Id]
                 ORDER BY CASE WHEN s.[Status] = N'Replaced' THEN 1 ELSE 0 END,
                          s.[StartsAtUtc] DESC, s.[Id] DESC) x
    WHERE t.[Status] = N'Active'
      AND x.[Status] <> N'Active';

/* M8. NormalizeMasterSchema: Pending registrations that share an email after the clean-up.
     NOT FATAL. The migration demotes the older rows to Rejected.
   Meaning: the migration lower-cases and trims the email of every Pending row, then keeps the
            newest row per email and sets the others to Rejected with the reason "Superseded by
            newer pending registration during 3NF migration." This is also what makes
            UX_TenantRegistrations_PendingEmail safe to create. A row that shows here will stop
            being Pending.
   Expected: zero rows.
   Fix: none, unless one of these people must stay Pending. Then reject the other row by hand
        first, with a reason the owner approves. Do not delete the row.                          */
IF OBJECT_ID(N'dbo.TenantRegistrations') IS NULL
    SELECT N'M8: no TenantRegistrations table. Nothing to check.' AS Note;
ELSE
BEGIN
    ;WITH pending AS (
        SELECT [Id], [Email], [BusinessName], [SubmittedAtUtc],
               LOWER(LTRIM(RTRIM([Email]))) AS NormalizedEmail,
               ROW_NUMBER() OVER (PARTITION BY LOWER(LTRIM(RTRIM([Email])))
                                  ORDER BY [SubmittedAtUtc] DESC, [Id] DESC) AS rn
        FROM dbo.TenantRegistrations
        WHERE [Status] = N'Pending'
    )
    SELECT [Id], [BusinessName], [Email], [NormalizedEmail], [SubmittedAtUtc], N'will become Rejected' AS Effect
    FROM pending WHERE rn > 1;
END

/* M9. NormalizeMasterSchema: several registrations that point at one tenant. NOT FATAL. The
     migration keeps one link and sets TenantId = NULL on the rest.
   Meaning: UX_TenantRegistrations_TenantId is unique with the filter TenantId IS NOT NULL. The
            migration ranks the rows of each tenant (Approved first, then newest SubmittedAtUtc)
            and clears TenantId on every row after the first. That row keeps its history but loses
            the link to the tenant.
   Expected: zero rows.
   Fix: none, unless a specific row must keep the link. Clear the other links by hand first.        */
IF OBJECT_ID(N'dbo.TenantRegistrations') IS NULL
    SELECT N'M9: no TenantRegistrations table. Nothing to check.' AS Note;
ELSE
BEGIN
    ;WITH linked AS (
        SELECT [Id], [TenantId], [Email], [Status], [SubmittedAtUtc],
               ROW_NUMBER() OVER (PARTITION BY [TenantId]
                                  ORDER BY CASE WHEN [Status] = N'Approved' THEN 0 ELSE 1 END,
                                           [SubmittedAtUtc] DESC, [Id] DESC) AS rn
        FROM dbo.TenantRegistrations
        WHERE [TenantId] IS NOT NULL
    )
    SELECT [Id], [TenantId], [Email], [Status], [SubmittedAtUtc], N'TenantId will be set to NULL' AS Effect
    FROM linked WHERE rn > 1;
END

/* M10. NormalizeMasterSchema: ReviewedByUserId that points at no user. NOT FATAL. The migration
      sets it to NULL, and that is what lets the new foreign key pass.
   Meaning: FK_TenantRegistrations_AspNetUsers_ReviewedByUserId is added after this clean-up. The
            row keeps its review date but loses who reviewed it. Without the clean-up, the key
            would fail with Ms 547.
   Expected: zero rows.
   Fix: report them. If the reviewer matters, find the right user first. Do not delete the row.     */
IF OBJECT_ID(N'dbo.TenantRegistrations') IS NULL OR OBJECT_ID(N'dbo.AspNetUsers') IS NULL
    SELECT N'M10: no TenantRegistrations or AspNetUsers table. Nothing to check.' AS Note;
ELSE
    SELECT r.[Id], r.[Email], r.[Status], r.[ReviewedByUserId]
    FROM dbo.TenantRegistrations r
    WHERE r.[ReviewedByUserId] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers u WHERE u.[Id] = r.[ReviewedByUserId]);

/* M11. NormalizeMasterSchema drops three columns. This lists the values that go away.
      NOT FATAL. Informational only.
   Meaning: Tenants.PlanId and Tenants.ExpiresAtUtc are dropped because Subscriptions is now the
            single source of truth (M-01), and AspNetUsers.BranchId is dropped because a login
            belongs to a tenant, not to a branch. The application already reads the plan and the
            expiry from the newest non-Replaced Subscription, so a difference between the two
            columns is not a loss. A user BranchId value has no other home, so it is a real loss.
   Expected: zero rows from both results.
   Fix: none for the plan and the expiry. For a user BranchId that must survive, write it down now:
        the column is gone after the script.                                                      */
IF COL_LENGTH(N'dbo.Tenants', N'PlanId') IS NULL
    SELECT N'M11a: Tenants.PlanId and ExpiresAtUtc are gone, so this check has run.' AS Note;
ELSE
    EXEC sp_executesql N'
        SELECT t.[Id], t.[Name],
               t.[PlanId] AS TenantsPlanId, x.[PlanId] AS SubscriptionPlanId,
               t.[ExpiresAtUtc] AS TenantsExpiresAtUtc, x.[ExpiresAtUtc] AS SubscriptionExpiresAtUtc
        FROM dbo.Tenants t
        CROSS APPLY (SELECT TOP 1 s.[PlanId], s.[ExpiresAtUtc]
                     FROM dbo.Subscriptions s
                     WHERE s.[TenantId] = t.[Id]
                     ORDER BY CASE WHEN s.[Status] = N''Replaced'' THEN 1 ELSE 0 END,
                              s.[StartsAtUtc] DESC, s.[Id] DESC) x
        WHERE x.[PlanId] <> t.[PlanId]
           OR (t.[ExpiresAtUtc] IS NOT NULL AND x.[ExpiresAtUtc] <> t.[ExpiresAtUtc]);';

IF COL_LENGTH(N'dbo.AspNetUsers', N'BranchId') IS NULL
    SELECT N'M11b: AspNetUsers.BranchId is gone, so this check has run.' AS Note;
ELSE
    EXEC sp_executesql N'
        SELECT COUNT(*) AS UsersWithBranchId FROM dbo.AspNetUsers WHERE [BranchId] IS NOT NULL;';

/* M12. NormalizeMasterSchema needs these objects to exist, because it drops them. Drift, not data.
   Meaning: DROP CONSTRAINT and DROP INDEX fail when the name is not there, and DROP COLUMN fails
            when the column is not there. Either one rolls the whole migration back.
   Expected: zero rows.
   Fix: STOP and report with the history table of that Master database. Do not repair by hand.
        Skip this check when M0 shows 20261211141025_NormalizeMasterSchema already applied: the
        objects are then gone by design.                                                         */
IF OBJECT_ID(N'dbo.[__EFMigrationsHistory]') IS NOT NULL
   AND EXISTS (SELECT 1 FROM dbo.[__EFMigrationsHistory]
               WHERE [MigrationId] = N'20261211141025_NormalizeMasterSchema')
    SELECT N'M12: NormalizeMasterSchema is already applied. This check does not apply.' AS Note;
ELSE
BEGIN
    WITH expectedColumn (TableName, ColumnName, Why) AS (
        SELECT * FROM (VALUES
            (N'Tenants', N'PlanId', N'dropped, and read by the backfill'),
            (N'Tenants', N'ExpiresAtUtc', N'dropped, and read by the backfill'),
            (N'AspNetUsers', N'BranchId', N'dropped')
        ) v(TableName, ColumnName, Why)
    )
    SELECT N'missing column' AS Kind, e.TableName, e.ColumnName, e.Why
    FROM expectedColumn e
    WHERE OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName)) IS NULL
       OR NOT EXISTS (SELECT 1 FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName))
                        AND c.name = e.ColumnName);

    WITH expectedIndex (IndexName, TableName, Why) AS (
        SELECT * FROM (VALUES
            (N'IX_Tenants_PlanId', N'Tenants', N'dropped'),
            (N'IX_TenantRegistrations_TenantId', N'TenantRegistrations', N'dropped, then created unique')
        ) v(IndexName, TableName, Why)
    )
    SELECT N'missing index' AS Kind, e.TableName, e.IndexName, e.Why
    FROM expectedIndex e
    WHERE NOT EXISTS (SELECT 1 FROM sys.indexes x
                      WHERE x.name = e.IndexName
                        AND x.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(e.TableName)));

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
                   WHERE name = N'FK_Tenants_Plans_PlanId'
                     AND parent_object_id = OBJECT_ID(N'dbo.Tenants'))
        SELECT N'missing foreign key' AS Kind, N'Tenants' AS TableName,
               N'FK_Tenants_Plans_PlanId' AS Name;
END
