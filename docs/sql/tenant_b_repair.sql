/*
 * Tenant B (Reyes Realty, database WayPlot_TenantB) - repair before and after migration
 * 20261211141029_NormalizeTenantSchema3NF
 *
 * ============================================================================
 * CAUSE (confirmed by running the migration and by reproducing the error)
 * ============================================================================
 * The migration's Phase 2f calls JSON_VALUE, JSON_QUERY and OPENJSON on
 * [Campaigns].[AudienceJson]. It guards them with ISJSON([AudienceJson]) = 1, but SQL Server does
 * not promise to evaluate an AND predicate left to right, so the JSON call can still reach a row
 * whose value is an empty string. ISJSON('') returns 0, while JSON_VALUE('') and OPENJSON('')
 * throw Msg 13609 "JSON text is not properly formatted. Unexpected character '.' is found at
 * position 0." That is the exact error the API logged.
 *
 * Tenant B has 2 such rows. Tenants A and C have none, which is why the migration passed there.
 *
 * ============================================================================
 * WHY THIS FILE HAS TWO STEPS
 * ============================================================================
 * Step 1 runs before the migration. Step 2 runs after it.
 *
 * [Campaigns].[AudienceJson] is nvarchar(2000) NOT NULL in Tenant B, so setting it to NULL is
 * refused (Msg 515, verified). The only value that is both valid JSON and carries no filter is
 * '{}'. But the migration derives the flag as
 *     AudienceFilterSet = CASE WHEN LEN(LTRIM(RTRIM(ISNULL([AudienceJson], N'')))) > 0 THEN 1 ELSE 0 END
 * so '{}' makes AudienceFilterSet = 1 for those two rows, where the empty string meant 0.
 * That matters: CampaignService refuses to submit a draft when AudienceFilterSet is false
 * ("Choose the audience before submitting the campaign"), and treats a filter with no rows as
 * "everyone". Leaving the flag at 1 would let two draft campaigns be submitted to every contact.
 * So step 2 puts the flag back to 0 for those two rows only, and only while they still have no
 * filter rows.
 *
 * ============================================================================
 * WHAT THIS CHANGES
 * ============================================================================
 * 2 rows of dbo.Campaigns, twice: AudienceJson '' -> '{}' before the migration, then
 * AudienceFilterSet 1 -> 0 after it. No row is deleted and no other row is touched.
 * Both are Draft campaigns (Sms channel) created by admin.b.
 *
 * ============================================================================
 * IDEMPOTENT
 * ============================================================================
 * Step 1 only matches rows that are still empty or whitespace, so a second run updates 0 rows.
 * Step 2 only matches those two ids while the flag is 1 and there are no filter rows.
 *
 * ============================================================================
 * ORDER
 * ============================================================================
 *   1. Preview (read-only)          -> expect 2 rows
 *   2. Repair                       -> expect (2 rows affected)
 *   3. Preview again                -> expect 0 rows
 *   4. Restart the API once, so TenantMigrator retries the migration
 *   5. Verify (read-only)           -> 20 migrations, both new tables, Status Active
 *   6. Preview the flag             -> expect 2 rows
 *   7. Correct the flag             -> expect (2 rows affected)
 *   8. Preview the flag again       -> expect 0 rows
 */

/* ------------------------------------------------------------------ */
/* 1. BEFORE THE MIGRATION - PREVIEW. Expect 2 rows.                  */
/* ------------------------------------------------------------------ */
SELECT Id, [Channel], [Status], LEN([AudienceJson]) AS Len, [UpdatedBy]
FROM dbo.[Campaigns]
WHERE [AudienceJson] IS NOT NULL
  AND LTRIM(RTRIM([AudienceJson])) = N'';

/* ------------------------------------------------------------------ */
/* 2. BEFORE THE MIGRATION - REPAIR. Expect (2 rows affected).        */
/* ------------------------------------------------------------------ */
UPDATE dbo.[Campaigns]
SET [AudienceJson] = N'{}',
    [UpdatedBy] = N'tb-repair',
    [UpdatedAtUtc] = SYSUTCDATETIME(),
    [Version] = [Version] + 1
WHERE [AudienceJson] IS NOT NULL
  AND LTRIM(RTRIM([AudienceJson])) = N'';

/* ------------------------------------------------------------------ */
/* 3. PREVIEW AGAIN. Expect 0 rows for the empty check, and the       */
/*    migration's own JSON calls must no longer throw.                */
/* ------------------------------------------------------------------ */
SELECT COUNT(*) AS RemainingEmpty
FROM dbo.[Campaigns]
WHERE [AudienceJson] IS NOT NULL
  AND LTRIM(RTRIM([AudienceJson])) = N'';

SELECT
    (SELECT COUNT(*) FROM dbo.[Campaigns] c
     CROSS APPLY OPENJSON(c.[AudienceJson], '$.ParcelIds') j) AS OpenJsonRows,
    (SELECT COUNT(*) FROM dbo.[Campaigns] c
     WHERE JSON_VALUE(c.[AudienceJson], '$.Source') IS NOT NULL) AS SourcedRows;

/* ------------------------------------------------------------------ */
/* 4. Restart the API once. TenantMigrator retries Tenant B because   */
/*    its status is Failed. Then run 5, 6, 7 and 8.                   */
/* ------------------------------------------------------------------ */

/* ------------------------------------------------------------------ */
/* 5. AFTER THE MIGRATION - VERIFY. WayPlot_TenantB.                  */
/* ------------------------------------------------------------------ */
-- SELECT COUNT(*) AS Applied FROM dbo.__EFMigrationsHistory;        -- expect 20
-- SELECT OBJECT_ID(N'dbo.ContactReferrals') AS ContactReferrals;    -- expect NOT NULL
-- SELECT OBJECT_ID(N'dbo.BranchCommissionSplits') AS BranchSplits;  -- expect NOT NULL

/* ------------------------------------------------------------------ */
/* 6. AFTER THE MIGRATION - PREVIEW THE FLAG. Expect 2 rows.          */
/* ------------------------------------------------------------------ */
SELECT c.Id, c.[Channel], c.[Status], c.[AudienceFilterSet], c.[AudienceFilterSource],
       (SELECT COUNT(*) FROM dbo.[CampaignFilterParcels] p WHERE p.[CampaignId] = c.[Id] AND p.[IsDeleted] = 0) AS FilterParcels,
       (SELECT COUNT(*) FROM dbo.[CampaignFilterTemperatures] t WHERE t.[CampaignId] = c.[Id] AND t.[IsDeleted] = 0) AS FilterTemperatures
FROM dbo.[Campaigns] c
WHERE c.[Id] IN ('89B706CD-C3C7-42CC-B433-75EB1486AD1B', '9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32')
  AND c.[AudienceFilterSet] = 1;

/* ------------------------------------------------------------------ */
/* 7. AFTER THE MIGRATION - CORRECT THE FLAG. Expect (2 rows).        */
/*    Only those two ids, only while the flag is 1, and only when     */
/*    they still carry no parcel and no temperature filter row.       */
/* ------------------------------------------------------------------ */
UPDATE c
SET c.[AudienceFilterSet] = 0,
    c.[AudienceFilterSource] = NULL,
    c.[UpdatedBy] = N'tb-repair',
    c.[UpdatedAtUtc] = SYSUTCDATETIME(),
    c.[Version] = c.[Version] + 1
FROM dbo.[Campaigns] c
WHERE c.[Id] IN ('89B706CD-C3C7-42CC-B433-75EB1486AD1B', '9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32')
  AND c.[AudienceFilterSet] = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.[CampaignFilterParcels] p WHERE p.[CampaignId] = c.[Id] AND p.[IsDeleted] = 0)
  AND NOT EXISTS (SELECT 1 FROM dbo.[CampaignFilterTemperatures] t WHERE t.[CampaignId] = c.[Id] AND t.[IsDeleted] = 0);

/* ------------------------------------------------------------------ */
/* 8. AFTER THE MIGRATION - PREVIEW AGAIN. Expect 0 rows.             */
/* ------------------------------------------------------------------ */
-- SELECT COUNT(*) AS FlagStillSet
-- FROM dbo.[Campaigns]
-- WHERE [Id] IN ('89B706CD-C3C7-42CC-B433-75EB1486AD1B', '9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32')
--   AND [AudienceFilterSet] = 1;

/* ------------------------------------------------------------------ */
/* 9. WayPlot_Master. Read only, no edit.                             */
/* ------------------------------------------------------------------ */
-- SELECT Name, Status, SchemaVersion FROM dbo.Tenants WHERE Name = N'Reyes Realty';
-- expect Status = Active, SchemaVersion = 20
