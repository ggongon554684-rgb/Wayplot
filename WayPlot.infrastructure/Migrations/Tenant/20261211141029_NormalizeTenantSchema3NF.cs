using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class NormalizeTenantSchema3NF : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ====================================================================================
            // PHASE 1: Create all 10 normalized tables and add new columns while legacy columns
            // still exist so every historical record can be backfilled deterministically.
            // ====================================================================================

            migrationBuilder.Sql("""
                UPDATE [ReferralBonuses]
                SET [ReferrerName] = LEFT([ReferrerName], 150)
                WHERE LEN([ReferrerName]) > 150;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "ReferrerName",
                table: "ReferralBonuses",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<Guid>(
                name: "ExternalReferrerId",
                table: "ReferralBonuses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferrerKind",
                table: "ReferralBonuses",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "External");

            migrationBuilder.AddColumn<string>(
                name: "RecipientKind",
                table: "Commissions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Staff");

            migrationBuilder.AddColumn<bool>(
                name: "AudienceFilterSet",
                table: "Campaigns",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AudienceFilterSource",
                table: "Campaigns",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ActionDismissals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Signature = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DismissedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionDismissals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActionDismissals_Staffs_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staffs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CampaignFilterParcels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParcelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignFilterParcels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignFilterParcels_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignFilterParcels_Parcels_ParcelId",
                        column: x => x.ParcelId,
                        principalTable: "Parcels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CampaignFilterTemperatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Temperature = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignFilterTemperatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignFilterTemperatures_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommissionRuleVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleVersion = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CommissionType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CommissionAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AgentSharePercent = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CompanySharePercent = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BranchManagerSharePercent = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferralType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferralAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PayableTiming = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommissionRuleVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExternalReferrers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PhoneNormalized = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalReferrers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Utilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Utilities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommissionRuleAgentOverrides",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CalculationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommissionRuleAgentOverrides", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommissionRuleAgentOverrides_CommissionRuleVersions_RuleVersionId",
                        column: x => x.RuleVersionId,
                        principalTable: "CommissionRuleVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommissionRuleAgentOverrides_Staffs_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staffs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommissionRuleParcelOverrides",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParcelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CalculationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommissionRuleParcelOverrides", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommissionRuleParcelOverrides_CommissionRuleVersions_RuleVersionId",
                        column: x => x.RuleVersionId,
                        principalTable: "CommissionRuleVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommissionRuleParcelOverrides_Parcels_ParcelId",
                        column: x => x.ParcelId,
                        principalTable: "Parcels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContactReferrals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferrerContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReferrerStaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExternalReferrerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactReferrals", x => x.Id);
                    table.CheckConstraint("CK_ContactReferrals_ExactlyOneReferrer", "([Kind] = N'Contact' AND [ReferrerContactId] IS NOT NULL AND [ReferrerContactId] <> [ContactId] AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([Kind] = N'Staff' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([Kind] = N'External' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ContactReferrals_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContactReferrals_Contacts_ReferrerContactId",
                        column: x => x.ReferrerContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContactReferrals_ExternalReferrers_ExternalReferrerId",
                        column: x => x.ExternalReferrerId,
                        principalTable: "ExternalReferrers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContactReferrals_Staffs_ReferrerStaffId",
                        column: x => x.ReferrerStaffId,
                        principalTable: "Staffs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ParcelUtilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParcelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UtilityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParcelUtilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParcelUtilities_Parcels_ParcelId",
                        column: x => x.ParcelId,
                        principalTable: "Parcels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParcelUtilities_Utilities_UtilityId",
                        column: x => x.UtilityId,
                        principalTable: "Utilities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // ====================================================================================
            // PHASE 2: History-preserving deterministic SQL backfill & preflight integrity checks.
            // No business history is hard-deleted; legacy Settings JSON rows are soft-deleted.
            // Executed via sp_executesql so SQL Server defers name resolution until Phase 1 tables
            // and columns exist, and so idempotent SQL script re-runs succeed after Phase 3 drops.
            // ====================================================================================

            migrationBuilder.Sql(DynamicSql("""
                DECLARE @nowUtc DATETIME2 = SYSUTCDATETIME();

                -- 2a. Backfill ActionDismissals from Settings['action-dismissals.v1'] (N-17).
                IF EXISTS (SELECT 1 FROM [Settings] WHERE [Key] = N'action-dismissals.v1' AND [IsDeleted] = 0 AND ISJSON([Value]) = 1)
                BEGIN
                    ;WITH raw_dismissals AS (
                        SELECT
                            TRY_CAST(j.[StaffId] AS UNIQUEIDENTIFIER) AS StaffId,
                            LEFT(LTRIM(RTRIM(j.[Signature])), 200) AS Signature,
                            ISNULL(TRY_CAST(j.[DismissedAtUtc] AS DATETIME2), @nowUtc) AS DismissedAtUtc
                        FROM [Settings] s
                        CROSS APPLY OPENJSON(s.[Value]) WITH (
                            [Signature] NVARCHAR(200) '$.Signature',
                            [DismissedAtUtc] NVARCHAR(64) '$.DismissedAtUtc',
                            [StaffId] NVARCHAR(64) '$.StaffId'
                        ) j
                        WHERE s.[Key] = N'action-dismissals.v1'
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
                    SELECT NEWID(), d.StaffId, d.Signature, d.DismissedAtUtc, d.DismissedAtUtc, N'3nf-migration', d.DismissedAtUtc, N'3nf-migration', 1, N'Pending', 0
                    FROM deduped d
                    WHERE d.rn = 1;

                    UPDATE [Settings]
                    SET [IsDeleted] = 1, [UpdatedAtUtc] = @nowUtc, [UpdatedBy] = N'3nf-migration', [Version] = [Version] + 1
                    WHERE [Key] = N'action-dismissals.v1' AND [IsDeleted] = 0;
                END

                -- 2b. Backfill CommissionRuleVersions & Agent/Parcel Override junctions from Settings['deals.commission-rules'] (N-17).
                IF EXISTS (SELECT 1 FROM [Settings] WHERE [Key] = N'deals.commission-rules' AND [IsDeleted] = 0 AND ISJSON([Value]) = 1)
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
                            LEFT(ISNULL(NULLIF(LTRIM(RTRIM(h.[ChangedBy])), N''), N'3nf-migration'), 100) AS ChangedBy,
                            CASE h.[CommissionType]
                                WHEN N'0' THEN N'Fixed' WHEN N'Fixed' THEN N'Fixed'
                                ELSE N'Percent'
                            END AS CommissionType,
                            ISNULL(TRY_CAST(h.[CommissionAmount] AS DECIMAL(18,2)), 5.00) AS CommissionAmount,
                            ISNULL(TRY_CAST(h.[AgentSharePercent] AS DECIMAL(18,2)), 50.00) AS AgentSharePercent,
                            ISNULL(TRY_CAST(h.[CompanySharePercent] AS DECIMAL(18,2)), 50.00) AS CompanySharePercent,
                            ISNULL(TRY_CAST(h.[BranchManagerSharePercent] AS DECIMAL(18,2)), 0.00) AS BranchManagerSharePercent,
                            CASE h.[ReferralType]
                                WHEN N'1' THEN N'Percent' WHEN N'Percent' THEN N'Percent'
                                ELSE N'Fixed'
                            END AS ReferralType,
                            ISNULL(TRY_CAST(h.[ReferralAmount] AS DECIMAL(18,2)), 100.00) AS ReferralAmount,
                            CASE h.[PayableTiming]
                                WHEN N'0' THEN N'OnConfirmation' WHEN N'OnConfirmation' THEN N'OnConfirmation'
                                ELSE N'AfterDownPayment'
                            END AS PayableTiming,
                            h.[Overrides] AS OverridesJson,
                            ROW_NUMBER() OVER (PARTITION BY TRY_CAST(h.[Version] AS INT) ORDER BY ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) DESC) AS rn
                        FROM [Settings] s
                        CROSS APPLY OPENJSON(s.[Value], '$.History') WITH (
                            [Version] NVARCHAR(32) '$.Version',
                            [ChangedAtUtc] NVARCHAR(64) '$.ChangedAtUtc',
                            [ChangedBy] NVARCHAR(100) '$.ChangedBy',
                            [CommissionType] NVARCHAR(30) '$.CommissionType',
                            [CommissionAmount] NVARCHAR(64) '$.CommissionAmount',
                            [AgentSharePercent] NVARCHAR(64) '$.AgentSharePercent',
                            [CompanySharePercent] NVARCHAR(64) '$.CompanySharePercent',
                            [BranchManagerSharePercent] NVARCHAR(64) '$.BranchManagerSharePercent',
                            [ReferralType] NVARCHAR(30) '$.ReferralType',
                            [ReferralAmount] NVARCHAR(64) '$.ReferralAmount',
                            [PayableTiming] NVARCHAR(30) '$.PayableTiming',
                            [Overrides] NVARCHAR(MAX) '$.Overrides' AS JSON
                        ) h
                        WHERE s.[Key] = N'deals.commission-rules'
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
                            LEFT(ISNULL(NULLIF(LTRIM(RTRIM(h.[ChangedBy])), N''), N'3nf-migration'), 100) AS ChangedBy,
                            CASE h.[CommissionType]
                                WHEN N'0' THEN N'Fixed' WHEN N'Fixed' THEN N'Fixed'
                                ELSE N'Percent'
                            END AS CommissionType,
                            ISNULL(TRY_CAST(h.[CommissionAmount] AS DECIMAL(18,2)), 5.00) AS CommissionAmount,
                            ISNULL(TRY_CAST(h.[AgentSharePercent] AS DECIMAL(18,2)), 50.00) AS AgentSharePercent,
                            ISNULL(TRY_CAST(h.[CompanySharePercent] AS DECIMAL(18,2)), 50.00) AS CompanySharePercent,
                            ISNULL(TRY_CAST(h.[BranchManagerSharePercent] AS DECIMAL(18,2)), 0.00) AS BranchManagerSharePercent,
                            CASE h.[ReferralType]
                                WHEN N'1' THEN N'Percent' WHEN N'Percent' THEN N'Percent'
                                ELSE N'Fixed'
                            END AS ReferralType,
                            ISNULL(TRY_CAST(h.[ReferralAmount] AS DECIMAL(18,2)), 100.00) AS ReferralAmount,
                            CASE h.[PayableTiming]
                                WHEN N'0' THEN N'OnConfirmation' WHEN N'OnConfirmation' THEN N'OnConfirmation'
                                ELSE N'AfterDownPayment'
                            END AS PayableTiming,
                            ROW_NUMBER() OVER (PARTITION BY TRY_CAST(h.[Version] AS INT) ORDER BY ISNULL(TRY_CAST(h.[ChangedAtUtc] AS DATETIME2), @nowUtc) DESC) AS rn
                        FROM [Settings] s
                        CROSS APPLY OPENJSON(s.[Value], '$.History') WITH (
                            [Version] NVARCHAR(32) '$.Version',
                            [ChangedAtUtc] NVARCHAR(64) '$.ChangedAtUtc',
                            [ChangedBy] NVARCHAR(100) '$.ChangedBy',
                            [CommissionType] NVARCHAR(30) '$.CommissionType',
                            [CommissionAmount] NVARCHAR(64) '$.CommissionAmount',
                            [AgentSharePercent] NVARCHAR(64) '$.AgentSharePercent',
                            [CompanySharePercent] NVARCHAR(64) '$.CompanySharePercent',
                            [BranchManagerSharePercent] NVARCHAR(64) '$.BranchManagerSharePercent',
                            [ReferralType] NVARCHAR(30) '$.ReferralType',
                            [ReferralAmount] NVARCHAR(64) '$.ReferralAmount',
                            [PayableTiming] NVARCHAR(30) '$.PayableTiming'
                        ) h
                        WHERE s.[Key] = N'deals.commission-rules'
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
                        h.ChangedAtUtc, h.ChangedBy, h.ChangedAtUtc, h.ChangedBy, 1, N'Pending', 0
                    FROM history_rows h
                    INNER JOIN @ruleMap m ON m.RuleVersion = h.RuleVersion
                    WHERE h.rn = 1;

                    ;WITH agent_ov AS (
                        SELECT
                            m.RecordId AS RuleVersionId,
                            TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) AS StaffId,
                            CASE o.[Type] WHEN N'0' THEN N'Fixed' WHEN N'Fixed' THEN N'Fixed' ELSE N'Percent' END AS CalculationType,
                            ISNULL(TRY_CAST(o.[Amount] AS DECIMAL(18,2)), 0.00) AS Amount,
                            ROW_NUMBER() OVER (PARTITION BY m.RecordId, TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) ORDER BY m.RecordId) AS rn
                        FROM @ruleMap m
                        CROSS APPLY OPENJSON(m.OverridesJson) WITH (
                            [Scope] NVARCHAR(30) '$.Scope',
                            [TargetId] NVARCHAR(64) '$.TargetId',
                            [Type] NVARCHAR(30) '$.Type',
                            [Amount] NVARCHAR(64) '$.Amount'
                        ) o
                        WHERE m.OverridesJson IS NOT NULL AND ISJSON(m.OverridesJson) = 1
                          AND o.[Scope] IN (N'0', N'Agent')
                    )
                    INSERT INTO [CommissionRuleAgentOverrides] (
                        [Id], [RuleVersionId], [StaffId], [CalculationType], [Amount],
                        [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                    SELECT
                        NEWID(), a.RuleVersionId, a.StaffId, a.CalculationType, a.Amount,
                        @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                    FROM agent_ov a
                    INNER JOIN [Staffs] st ON st.[Id] = a.StaffId
                    WHERE a.rn = 1;

                    ;WITH parcel_ov AS (
                        SELECT
                            m.RecordId AS RuleVersionId,
                            TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) AS ParcelId,
                            CASE o.[Type] WHEN N'0' THEN N'Fixed' WHEN N'Fixed' THEN N'Fixed' ELSE N'Percent' END AS CalculationType,
                            ISNULL(TRY_CAST(o.[Amount] AS DECIMAL(18,2)), 0.00) AS Amount,
                            ROW_NUMBER() OVER (PARTITION BY m.RecordId, TRY_CAST(o.[TargetId] AS UNIQUEIDENTIFIER) ORDER BY m.RecordId) AS rn
                        FROM @ruleMap m
                        CROSS APPLY OPENJSON(m.OverridesJson) WITH (
                            [Scope] NVARCHAR(30) '$.Scope',
                            [TargetId] NVARCHAR(64) '$.TargetId',
                            [Type] NVARCHAR(30) '$.Type',
                            [Amount] NVARCHAR(64) '$.Amount'
                        ) o
                        WHERE m.OverridesJson IS NOT NULL AND ISJSON(m.OverridesJson) = 1
                          AND o.[Scope] IN (N'1', N'Parcel')
                    )
                    INSERT INTO [CommissionRuleParcelOverrides] (
                        [Id], [RuleVersionId], [ParcelId], [CalculationType], [Amount],
                        [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                    SELECT
                        NEWID(), p.RuleVersionId, p.ParcelId, p.CalculationType, p.Amount,
                        @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                    FROM parcel_ov p
                    INNER JOIN [Parcels] pa ON pa.[Id] = p.ParcelId
                    WHERE p.rn = 1;

                    UPDATE [Settings]
                    SET [IsDeleted] = 1, [UpdatedAtUtc] = @nowUtc, [UpdatedBy] = N'3nf-migration', [Version] = [Version] + 1
                    WHERE [Key] = N'deals.commission-rules' AND [IsDeleted] = 0;
                END

                -- 2c. Backfill Utilities + ParcelUtilities M:N junction from Parcels.Utilities (N-10).
                ;WITH split_utils AS (
                    SELECT DISTINCT
                        p.[Id] AS ParcelId,
                        LEFT(LTRIM(RTRIM(s.[value])), 60) AS UtilityName
                    FROM [Parcels] p
                    CROSS APPLY STRING_SPLIT(REPLACE(REPLACE(ISNULL(p.[Utilities], N''), N';', N','), N'/', N','), N',') s
                    WHERE LEN(LTRIM(RTRIM(s.[value]))) > 0
                ),
                distinct_names AS (
                    SELECT
                        UtilityName,
                        ROW_NUMBER() OVER (PARTITION BY LOWER(UtilityName) ORDER BY UtilityName) AS rn
                    FROM (SELECT DISTINCT UtilityName FROM split_utils) u
                )
                INSERT INTO [Utilities] ([Id], [Name], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT NEWID(), d.UtilityName, @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM distinct_names d
                WHERE d.rn = 1
                  AND NOT EXISTS (SELECT 1 FROM [Utilities] u WHERE LOWER(u.[Name]) = LOWER(d.UtilityName) AND u.[IsDeleted] = 0);

                ;WITH split_utils AS (
                    SELECT DISTINCT
                        p.[Id] AS ParcelId,
                        LEFT(LTRIM(RTRIM(s.[value])), 60) AS UtilityName
                    FROM [Parcels] p
                    CROSS APPLY STRING_SPLIT(REPLACE(REPLACE(ISNULL(p.[Utilities], N''), N';', N','), N'/', N','), N',') s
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
                SELECT NEWID(), l.ParcelId, l.UtilityId, @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM links l;

                -- 2d. Backfill ExternalReferrers and ContactReferrals from Contacts (N-03).
                -- Contact-based referrals
                INSERT INTO [ContactReferrals] (
                    [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
                    [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT
                    NEWID(), c.[Id], N'Contact', c.[ReferrerContactId], NULL, NULL,
                    c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], 1, N'Pending', c.[IsDeleted]
                FROM [Contacts] c
                INNER JOIN [Contacts] rc ON rc.[Id] = c.[ReferrerContactId]
                WHERE c.[ReferrerContactId] IS NOT NULL
                  AND c.[ReferrerContactId] <> c.[Id];

                -- Staff-based referrals (when no valid contact referral was migrated)
                INSERT INTO [ContactReferrals] (
                    [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
                    [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT
                    NEWID(), c.[Id], N'Staff', NULL, c.[ReferrerStaffId], NULL,
                    c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], 1, N'Pending', c.[IsDeleted]
                FROM [Contacts] c
                INNER JOIN [Staffs] rs ON rs.[Id] = c.[ReferrerStaffId]
                WHERE c.[ReferrerStaffId] IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id]);

                -- External referrers from Contacts
                ;WITH ext_src AS (
                    SELECT
                        c.[Id] AS ContactId,
                        LEFT(LTRIM(RTRIM(c.[ReferrerName])), 150) AS FullName,
                        LEFT(ISNULL(LTRIM(RTRIM(c.[ReferrerPhone])), N''), 30) AS Phone,
                        CASE
                            WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')) = 11
                             AND REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'') LIKE N'09[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'
                            THEN REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')
                            ELSE NULL
                        END AS PhoneNormalized
                    FROM [Contacts] c
                    WHERE NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id])
                      AND LEN(LTRIM(RTRIM(ISNULL(c.[ReferrerName], N'')))) > 0
                ),
                ext_dedup AS (
                    SELECT
                        FullName,
                        Phone,
                        PhoneNormalized,
                        ROW_NUMBER() OVER (
                            PARTITION BY ISNULL(PhoneNormalized, N'NAME:' + LOWER(FullName) + N'|' + Phone)
                            ORDER BY ContactId
                        ) AS rn
                    FROM ext_src
                )
                INSERT INTO [ExternalReferrers] ([Id], [FullName], [Phone], [PhoneNormalized], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT NEWID(), e.FullName, e.Phone, e.PhoneNormalized, @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM ext_dedup e
                WHERE e.rn = 1;

                ;WITH ext_src AS (
                    SELECT
                        c.[Id] AS ContactId,
                        c.[CreatedAtUtc], c.[CreatedBy], c.[UpdatedAtUtc], c.[UpdatedBy], c.[IsDeleted],
                        LEFT(LTRIM(RTRIM(c.[ReferrerName])), 150) AS FullName,
                        LEFT(ISNULL(LTRIM(RTRIM(c.[ReferrerPhone])), N''), 30) AS Phone,
                        CASE
                            WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')) = 11
                             AND REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'') LIKE N'09[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'
                            THEN REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(c.[ReferrerPhone], N''), N' ', N''), N'-', N''), N'(', N''), N')', N'')
                            ELSE NULL
                        END AS PhoneNormalized
                    FROM [Contacts] c
                    WHERE NOT EXISTS (SELECT 1 FROM [ContactReferrals] cr WHERE cr.[ContactId] = c.[Id])
                      AND LEN(LTRIM(RTRIM(ISNULL(c.[ReferrerName], N'')))) > 0
                )
                INSERT INTO [ContactReferrals] (
                    [Id], [ContactId], [Kind], [ReferrerContactId], [ReferrerStaffId], [ExternalReferrerId],
                    [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT
                    NEWID(), s.ContactId, N'External', NULL, NULL, er.[Id],
                    s.CreatedAtUtc, s.CreatedBy, s.UpdatedAtUtc, s.UpdatedBy, 1, N'Pending', s.IsDeleted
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
                SET rb.[ReferrerKind] = N'Contact',
                    rb.[ReferrerStaffId] = NULL,
                    rb.[ExternalReferrerId] = NULL
                FROM [ReferralBonuses] rb
                WHERE rb.[ReferrerContactId] IS NOT NULL
                  AND EXISTS (SELECT 1 FROM [Contacts] c WHERE c.[Id] = rb.[ReferrerContactId]);

                UPDATE rb
                SET rb.[ReferrerKind] = N'Staff',
                    rb.[ReferrerContactId] = NULL,
                    rb.[ExternalReferrerId] = NULL
                FROM [ReferralBonuses] rb
                WHERE (rb.[ReferrerContactId] IS NULL OR NOT EXISTS (SELECT 1 FROM [Contacts] c WHERE c.[Id] = rb.[ReferrerContactId]))
                  AND rb.[ReferrerStaffId] IS NOT NULL
                  AND EXISTS (SELECT 1 FROM [Staffs] st WHERE st.[Id] = rb.[ReferrerStaffId]);

                -- Remaining ReferralBonuses are External: link to ContactReferral.ExternalReferrerId when present.
                UPDATE rb
                SET rb.[ReferrerKind] = N'External',
                    rb.[ReferrerContactId] = NULL,
                    rb.[ReferrerStaffId] = NULL,
                    rb.[ExternalReferrerId] = cr.[ExternalReferrerId]
                FROM [ReferralBonuses] rb
                INNER JOIN [Deals] d ON d.[Id] = rb.[DealId]
                INNER JOIN [ContactReferrals] cr ON cr.[ContactId] = d.[ContactId] AND cr.[ExternalReferrerId] IS NOT NULL
                WHERE rb.[ReferrerKind] NOT IN (N'Contact', N'Staff')
                   OR (rb.[ReferrerKind] = N'Contact' AND rb.[ReferrerContactId] IS NULL)
                   OR (rb.[ReferrerKind] = N'Staff' AND rb.[ReferrerStaffId] IS NULL);

                -- Any external bonus still missing ExternalReferrerId gets a dedicated ExternalReferrers record from its name snapshot.
                INSERT INTO [ExternalReferrers] ([Id], [FullName], [Phone], [PhoneNormalized], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT DISTINCT
                    NEWID(),
                    LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''), N'External referrer'), 150),
                    N'',
                    NULL,
                    @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM [ReferralBonuses] rb
                WHERE rb.[ReferrerKind] = N'External'
                  AND rb.[ExternalReferrerId] IS NULL
                  AND NOT EXISTS (
                      SELECT 1 FROM [ExternalReferrers] e
                      WHERE e.[PhoneNormalized] IS NULL
                        AND e.[Phone] = N''
                        AND LOWER(e.[FullName]) = LOWER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''), N'External referrer'), 150))
                  );

                UPDATE rb
                SET rb.[ReferrerKind] = N'External',
                    rb.[ReferrerContactId] = NULL,
                    rb.[ReferrerStaffId] = NULL,
                    rb.[ExternalReferrerId] = er.[Id]
                FROM [ReferralBonuses] rb
                CROSS APPLY (
                    SELECT TOP 1 e.[Id]
                    FROM [ExternalReferrers] e
                    WHERE e.[PhoneNormalized] IS NULL
                      AND e.[Phone] = N''
                      AND LOWER(e.[FullName]) = LOWER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(rb.[ReferrerName])), N''), N'External referrer'), 150))
                    ORDER BY e.[Id]
                ) er
                WHERE rb.[ReferrerKind] = N'External'
                  AND rb.[ExternalReferrerId] IS NULL;

                -- Soft-delete duplicate active ReferralBonuses per DealId so UX_ReferralBonuses_DealId succeeds cleanly.
                WITH dup_bonus AS (
                    SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [DealId] ORDER BY [UpdatedAtUtc] DESC, [Id] DESC) AS rn
                    FROM [ReferralBonuses]
                    WHERE [IsDeleted] = 0
                )
                UPDATE rb
                SET rb.[IsDeleted] = 1, rb.[UpdatedAtUtc] = @nowUtc, rb.[UpdatedBy] = N'3nf-migration', rb.[Version] = rb.[Version] + 1
                FROM [ReferralBonuses] rb
                INNER JOIN dup_bonus d ON d.[Id] = rb.[Id]
                WHERE d.rn > 1;

                -- 2f. Backfill CampaignFilterParcels, CampaignFilterTemperatures, AudienceFilterSet, AudienceFilterSource, and SelectedAtUtc (N-06, N-18).
                UPDATE [Campaigns]
                SET [AudienceFilterSet] = CASE WHEN LEN(LTRIM(RTRIM(ISNULL([AudienceJson], N'')))) > 0 THEN 1 ELSE 0 END;

                UPDATE c
                SET c.[AudienceFilterSource] = CASE JSON_VALUE(c.[AudienceJson], '$.Source')
                    WHEN N'0' THEN N'Signboard' WHEN N'Signboard' THEN N'Signboard'
                    WHEN N'1' THEN N'WalkIn'    WHEN N'WalkIn'    THEN N'WalkIn'
                    WHEN N'2' THEN N'PhoneCall' WHEN N'PhoneCall' THEN N'PhoneCall'
                    WHEN N'3' THEN N'Facebook'  WHEN N'Facebook'  THEN N'Facebook'
                    WHEN N'4' THEN N'Referral'  WHEN N'Referral'  THEN N'Referral'
                    WHEN N'5' THEN N'Other'     WHEN N'Other'     THEN N'Other'
                    WHEN N'6' THEN N'Import'    WHEN N'Import'    THEN N'Import'
                    ELSE NULL
                END
                FROM [Campaigns] c
                WHERE ISJSON(c.[AudienceJson]) = 1
                  AND JSON_VALUE(c.[AudienceJson], '$.Source') IS NOT NULL;

                ;WITH raw_fp AS (
                    SELECT DISTINCT
                        c.[Id] AS CampaignId,
                        TRY_CAST(j.[value] AS UNIQUEIDENTIFIER) AS ParcelId
                    FROM [Campaigns] c
                    CROSS APPLY OPENJSON(c.[AudienceJson], '$.ParcelIds') j
                    WHERE ISJSON(c.[AudienceJson]) = 1
                      AND JSON_QUERY(c.[AudienceJson], '$.ParcelIds') IS NOT NULL
                )
                INSERT INTO [CampaignFilterParcels] ([Id], [CampaignId], [ParcelId], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT NEWID(), fp.CampaignId, fp.ParcelId, @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM raw_fp fp
                INNER JOIN [Parcels] p ON p.[Id] = fp.ParcelId;

                ;WITH raw_ft AS (
                    SELECT DISTINCT
                        c.[Id] AS CampaignId,
                        CASE j.[value]
                            WHEN N'0' THEN N'Cold' WHEN N'Cold' THEN N'Cold'
                            WHEN N'1' THEN N'Warm' WHEN N'Warm' THEN N'Warm'
                            WHEN N'2' THEN N'Hot'  WHEN N'Hot'  THEN N'Hot'
                            ELSE NULL
                        END AS Temperature
                    FROM [Campaigns] c
                    CROSS APPLY OPENJSON(c.[AudienceJson], '$.Temperatures') j
                    WHERE ISJSON(c.[AudienceJson]) = 1
                      AND JSON_QUERY(c.[AudienceJson], '$.Temperatures') IS NOT NULL
                )
                INSERT INTO [CampaignFilterTemperatures] ([Id], [CampaignId], [Temperature], [CreatedAtUtc], [CreatedBy], [UpdatedAtUtc], [UpdatedBy], [Version], [SyncStatus], [IsDeleted])
                SELECT NEWID(), ft.CampaignId, ft.Temperature, @nowUtc, N'3nf-migration', @nowUtc, N'3nf-migration', 1, N'Pending', 0
                FROM raw_ft ft
                WHERE ft.Temperature IS NOT NULL;

                UPDATE [CampaignAudience]
                SET [SelectedAtUtc] = ISNULL(NULLIF([ConsentSnapshotAtUtc], '0001-01-01T00:00:00'), @nowUtc)
                WHERE [SelectedAtUtc] < '2000-01-01T00:00:00';

                -- 2g. Backfill Commissions.RecipientKind (N-12).
                UPDATE [Commissions]
                SET [RecipientKind] = CASE WHEN [RecipientStaffId] IS NULL THEN N'Company' ELSE N'Staff' END;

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
                WHERE d.rn > 1;
                """));

            // ====================================================================================
            // PHASE 3: Drop legacy FKs, indexes, and denormalized / redundant columns.
            // ====================================================================================

            migrationBuilder.DropForeignKey(
                name: "FK_Contacts_Staffs_ReferrerStaffId",
                table: "Contacts");

            migrationBuilder.DropForeignKey(
                name: "FK_LandownerPayouts_Owners_OwnerId",
                table: "LandownerPayouts");

            migrationBuilder.DropIndex(
                name: "IX_ReferralBonuses_DealId",
                table: "ReferralBonuses");

            migrationBuilder.DropIndex(
                name: "IX_LandownerPayouts_OwnerId",
                table: "LandownerPayouts");

            migrationBuilder.DropIndex(
                name: "IX_Contacts_ReferrerStaffId",
                table: "Contacts");

            migrationBuilder.DropIndex(
                name: "UX_CampaignAudience_Campaign_Contact_Channel",
                table: "CampaignAudience");

            migrationBuilder.DropColumn(name: "BranchId", table: "StageHistories");
            migrationBuilder.DropColumn(name: "BranchId", table: "Settings");
            migrationBuilder.DropColumn(name: "BranchId", table: "Payments");
            migrationBuilder.DropColumn(name: "Utilities", table: "Parcels");
            migrationBuilder.DropColumn(name: "BranchId", table: "ParcelPhotos");
            migrationBuilder.DropColumn(name: "StoragePath", table: "ParcelPhotos");
            migrationBuilder.DropColumn(name: "BranchId", table: "ParcelPhotoData");
            migrationBuilder.DropColumn(name: "BranchId", table: "Owners");
            migrationBuilder.DropColumn(name: "BranchId", table: "MessageLogs");
            migrationBuilder.DropColumn(name: "BranchId", table: "LandownerPayouts");
            migrationBuilder.DropColumn(name: "OwnerId", table: "LandownerPayouts");
            migrationBuilder.DropColumn(name: "BranchId", table: "Interactions");
            migrationBuilder.DropColumn(name: "BranchId", table: "DuplicateInquiries");
            migrationBuilder.DropColumn(name: "BranchId", table: "Documents");
            migrationBuilder.DropColumn(name: "StoragePath", table: "Documents");
            migrationBuilder.DropColumn(name: "BranchId", table: "DocumentData");
            migrationBuilder.DropColumn(name: "ReferrerContactId", table: "Contacts");
            migrationBuilder.DropColumn(name: "ReferrerName", table: "Contacts");
            migrationBuilder.DropColumn(name: "ReferrerPhone", table: "Contacts");
            migrationBuilder.DropColumn(name: "ReferrerStaffId", table: "Contacts");
            migrationBuilder.DropColumn(name: "BranchId", table: "Commissions");
            migrationBuilder.DropColumn(name: "RecipientRole", table: "Commissions");
            migrationBuilder.DropColumn(name: "AudienceJson", table: "Campaigns");
            migrationBuilder.DropColumn(name: "RecipientCount", table: "Campaigns");
            migrationBuilder.DropColumn(name: "BranchId", table: "CampaignPromotions");
            migrationBuilder.DropColumn(name: "BranchId", table: "CampaignAudience");
            migrationBuilder.DropColumn(name: "Channel", table: "CampaignAudience");
            migrationBuilder.DropColumn(name: "ConsentSnapshotAtUtc", table: "CampaignAudience");
            migrationBuilder.DropColumn(name: "BranchId", table: "Branches");
            migrationBuilder.DropColumn(name: "BranchId", table: "ReferralBonuses");

            // ====================================================================================
            // PHASE 4: Add all new indexes, CHECK constraints, and Foreign Keys.
            // ====================================================================================

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCases_ArchivedByStaffId",
                table: "ServiceCases",
                column: "ArchivedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCases_BranchId",
                table: "ServiceCases",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralBonuses_ExternalReferrerId",
                table: "ReferralBonuses",
                column: "ExternalReferrerId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralBonuses_ReferrerContactId",
                table: "ReferralBonuses",
                column: "ReferrerContactId");

            migrationBuilder.CreateIndex(
                name: "UX_ReferralBonuses_DealId",
                table: "ReferralBonuses",
                column: "DealId",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReferralBonuses_ExactlyOneReferrer",
                table: "ReferralBonuses",
                sql: "([ReferrerKind] = N'Contact' AND [ReferrerContactId] IS NOT NULL AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([ReferrerKind] = N'Staff' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR ([ReferrerKind] = N'External' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Parcels_BranchId",
                table: "Parcels",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "UX_Outbox_ChangeId",
                table: "Outbox",
                column: "ChangeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leads_BranchId",
                table: "Leads",
                column: "BranchId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Documents_TypeMatchesTarget",
                table: "Documents",
                sql: "([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt')) OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))");

            migrationBuilder.CreateIndex(
                name: "IX_Deals_BranchId",
                table: "Deals",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_BranchId",
                table: "Contacts",
                column: "BranchId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Commissions_RecipientKind",
                table: "Commissions",
                sql: "([RecipientKind] = N'Company' AND [RecipientStaffId] IS NULL) OR ([RecipientKind] = N'Staff' AND [RecipientStaffId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_BranchId",
                table: "Campaigns",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_MarkedSentByStaffId",
                table: "Campaigns",
                column: "MarkedSentByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_ReviewedByStaffId",
                table: "Campaigns",
                column: "ReviewedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_SubmittedByStaffId",
                table: "Campaigns",
                column: "SubmittedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionDismissals_StaffId_DismissedAtUtc",
                table: "ActionDismissals",
                columns: new[] { "StaffId", "DismissedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_ActionDismissals_Staff_Signature",
                table: "ActionDismissals",
                columns: new[] { "StaffId", "Signature" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignFilterParcels_ParcelId",
                table: "CampaignFilterParcels",
                column: "ParcelId");

            migrationBuilder.CreateIndex(
                name: "UX_CampaignFilterParcels_Campaign_Parcel",
                table: "CampaignFilterParcels",
                columns: new[] { "CampaignId", "ParcelId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_CampaignFilterTemperatures_Campaign_Temperature",
                table: "CampaignFilterTemperatures",
                columns: new[] { "CampaignId", "Temperature" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionRuleAgentOverrides_StaffId",
                table: "CommissionRuleAgentOverrides",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "UX_CommissionRuleAgentOverrides_Version_Staff",
                table: "CommissionRuleAgentOverrides",
                columns: new[] { "RuleVersionId", "StaffId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionRuleParcelOverrides_ParcelId",
                table: "CommissionRuleParcelOverrides",
                column: "ParcelId");

            migrationBuilder.CreateIndex(
                name: "UX_CommissionRuleParcelOverrides_Version_Parcel",
                table: "CommissionRuleParcelOverrides",
                columns: new[] { "RuleVersionId", "ParcelId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_CommissionRuleVersions_RuleVersion",
                table: "CommissionRuleVersions",
                column: "RuleVersion",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ContactReferrals_ExternalReferrerId",
                table: "ContactReferrals",
                column: "ExternalReferrerId");

            migrationBuilder.CreateIndex(
                name: "IX_ContactReferrals_ReferrerContactId",
                table: "ContactReferrals",
                column: "ReferrerContactId");

            migrationBuilder.CreateIndex(
                name: "IX_ContactReferrals_ReferrerStaffId",
                table: "ContactReferrals",
                column: "ReferrerStaffId");

            migrationBuilder.CreateIndex(
                name: "UX_ContactReferrals_ContactId",
                table: "ContactReferrals",
                column: "ContactId",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_ExternalReferrers_PhoneNormalized",
                table: "ExternalReferrers",
                column: "PhoneNormalized",
                unique: true,
                filter: "[PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ParcelUtilities_UtilityId",
                table: "ParcelUtilities",
                column: "UtilityId");

            migrationBuilder.CreateIndex(
                name: "UX_ParcelUtilities_Parcel_Utility",
                table: "ParcelUtilities",
                columns: new[] { "ParcelId", "UtilityId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_Utilities_Name",
                table: "Utilities",
                column: "Name",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Campaigns_Branches_BranchId",
                table: "Campaigns",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Campaigns_Staffs_MarkedSentByStaffId",
                table: "Campaigns",
                column: "MarkedSentByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Campaigns_Staffs_ReviewedByStaffId",
                table: "Campaigns",
                column: "ReviewedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Campaigns_Staffs_SubmittedByStaffId",
                table: "Campaigns",
                column: "SubmittedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Contacts_Branches_BranchId",
                table: "Contacts",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Deals_Branches_BranchId",
                table: "Deals",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Leads_Branches_BranchId",
                table: "Leads",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Parcels_Branches_BranchId",
                table: "Parcels",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralBonuses_Contacts_ReferrerContactId",
                table: "ReferralBonuses",
                column: "ReferrerContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralBonuses_ExternalReferrers_ExternalReferrerId",
                table: "ReferralBonuses",
                column: "ExternalReferrerId",
                principalTable: "ExternalReferrers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceCases_Branches_BranchId",
                table: "ServiceCases",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceCases_Staffs_ArchivedByStaffId",
                table: "ServiceCases",
                column: "ArchivedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Campaigns_Branches_BranchId", table: "Campaigns");
            migrationBuilder.DropForeignKey(name: "FK_Campaigns_Staffs_MarkedSentByStaffId", table: "Campaigns");
            migrationBuilder.DropForeignKey(name: "FK_Campaigns_Staffs_ReviewedByStaffId", table: "Campaigns");
            migrationBuilder.DropForeignKey(name: "FK_Campaigns_Staffs_SubmittedByStaffId", table: "Campaigns");
            migrationBuilder.DropForeignKey(name: "FK_Contacts_Branches_BranchId", table: "Contacts");
            migrationBuilder.DropForeignKey(name: "FK_Deals_Branches_BranchId", table: "Deals");
            migrationBuilder.DropForeignKey(name: "FK_Leads_Branches_BranchId", table: "Leads");
            migrationBuilder.DropForeignKey(name: "FK_Parcels_Branches_BranchId", table: "Parcels");
            migrationBuilder.DropForeignKey(name: "FK_ReferralBonuses_Contacts_ReferrerContactId", table: "ReferralBonuses");
            migrationBuilder.DropForeignKey(name: "FK_ReferralBonuses_ExternalReferrers_ExternalReferrerId", table: "ReferralBonuses");
            migrationBuilder.DropForeignKey(name: "FK_ServiceCases_Branches_BranchId", table: "ServiceCases");
            migrationBuilder.DropForeignKey(name: "FK_ServiceCases_Staffs_ArchivedByStaffId", table: "ServiceCases");

            migrationBuilder.DropTable(name: "ActionDismissals");
            migrationBuilder.DropTable(name: "CampaignFilterParcels");
            migrationBuilder.DropTable(name: "CampaignFilterTemperatures");
            migrationBuilder.DropTable(name: "CommissionRuleAgentOverrides");
            migrationBuilder.DropTable(name: "CommissionRuleParcelOverrides");
            migrationBuilder.DropTable(name: "ContactReferrals");
            migrationBuilder.DropTable(name: "ParcelUtilities");
            migrationBuilder.DropTable(name: "CommissionRuleVersions");
            migrationBuilder.DropTable(name: "ExternalReferrers");
            migrationBuilder.DropTable(name: "Utilities");

            migrationBuilder.DropIndex(name: "IX_ServiceCases_ArchivedByStaffId", table: "ServiceCases");
            migrationBuilder.DropIndex(name: "IX_ServiceCases_BranchId", table: "ServiceCases");
            migrationBuilder.DropIndex(name: "IX_ReferralBonuses_ExternalReferrerId", table: "ReferralBonuses");
            migrationBuilder.DropIndex(name: "IX_ReferralBonuses_ReferrerContactId", table: "ReferralBonuses");
            migrationBuilder.DropIndex(name: "UX_ReferralBonuses_DealId", table: "ReferralBonuses");
            migrationBuilder.DropCheckConstraint(name: "CK_ReferralBonuses_ExactlyOneReferrer", table: "ReferralBonuses");
            migrationBuilder.DropIndex(name: "IX_Parcels_BranchId", table: "Parcels");
            migrationBuilder.DropIndex(name: "UX_Outbox_ChangeId", table: "Outbox");
            migrationBuilder.DropIndex(name: "IX_Leads_BranchId", table: "Leads");
            migrationBuilder.DropCheckConstraint(name: "CK_Documents_TypeMatchesTarget", table: "Documents");
            migrationBuilder.DropIndex(name: "IX_Deals_BranchId", table: "Deals");
            migrationBuilder.DropIndex(name: "IX_Contacts_BranchId", table: "Contacts");
            migrationBuilder.DropCheckConstraint(name: "CK_Commissions_RecipientKind", table: "Commissions");
            migrationBuilder.DropIndex(name: "IX_Campaigns_BranchId", table: "Campaigns");
            migrationBuilder.DropIndex(name: "IX_Campaigns_MarkedSentByStaffId", table: "Campaigns");
            migrationBuilder.DropIndex(name: "IX_Campaigns_ReviewedByStaffId", table: "Campaigns");
            migrationBuilder.DropIndex(name: "IX_Campaigns_SubmittedByStaffId", table: "Campaigns");

            migrationBuilder.DropColumn(name: "ExternalReferrerId", table: "ReferralBonuses");
            migrationBuilder.DropColumn(name: "ReferrerKind", table: "ReferralBonuses");
            migrationBuilder.DropColumn(name: "RecipientKind", table: "Commissions");
            migrationBuilder.DropColumn(name: "AudienceFilterSet", table: "Campaigns");
            migrationBuilder.DropColumn(name: "AudienceFilterSource", table: "Campaigns");

            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "ReferralBonuses", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "StageHistories", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Settings", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AlterColumn<string>(
                name: "ReferrerName",
                table: "ReferralBonuses",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Payments", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Utilities", table: "Parcels", type: "nvarchar(max)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "ParcelPhotos", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "StoragePath", table: "ParcelPhotos", type: "nvarchar(max)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "ParcelPhotoData", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Owners", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "MessageLogs", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "LandownerPayouts", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "OwnerId", table: "LandownerPayouts", type: "uniqueidentifier", nullable: false, defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Interactions", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "DuplicateInquiries", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Documents", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "StoragePath", table: "Documents", type: "nvarchar(max)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "DocumentData", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "ReferrerContactId", table: "Contacts", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReferrerName", table: "Contacts", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReferrerPhone", table: "Contacts", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "ReferrerStaffId", table: "Contacts", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Commissions", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "RecipientRole", table: "Commissions", type: "nvarchar(max)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AudienceJson", table: "Campaigns", type: "nvarchar(2000)", maxLength: 2000, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<int>(name: "RecipientCount", table: "Campaigns", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "CampaignPromotions", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "CampaignAudience", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Channel", table: "CampaignAudience", type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<DateTime>(name: "ConsentSnapshotAtUtc", table: "CampaignAudience", type: "datetime2", nullable: false, defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
            migrationBuilder.AddColumn<Guid>(name: "BranchId", table: "Branches", type: "uniqueidentifier", nullable: true);

            migrationBuilder.CreateIndex(name: "IX_ReferralBonuses_DealId", table: "ReferralBonuses", column: "DealId");
            migrationBuilder.CreateIndex(name: "IX_LandownerPayouts_OwnerId", table: "LandownerPayouts", column: "OwnerId");
            migrationBuilder.CreateIndex(name: "IX_Contacts_ReferrerStaffId", table: "Contacts", column: "ReferrerStaffId");
            migrationBuilder.CreateIndex(
                name: "UX_CampaignAudience_Campaign_Contact_Channel",
                table: "CampaignAudience",
                columns: new[] { "CampaignId", "ContactId", "Channel" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Contacts_Staffs_ReferrerStaffId",
                table: "Contacts",
                column: "ReferrerStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LandownerPayouts_Owners_OwnerId",
                table: "LandownerPayouts",
                column: "OwnerId",
                principalTable: "Owners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        private static string DynamicSql(string sql) =>
            $"EXEC sp_executesql N'{sql.Replace("'", "''")}';";
    }
}
