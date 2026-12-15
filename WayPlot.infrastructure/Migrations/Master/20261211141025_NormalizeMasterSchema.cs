using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Master
{
    /// <inheritdoc />
    public partial class NormalizeMasterSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Phase 1: Preserve history and make Subscriptions the single source of truth for plan,
            // expiry and suspension before dropping duplicate columns from Tenants (M-01).
            // Executed via sp_executesql so SQL Server compiles it only when the migration runs,
            // keeping idempotent script re-runs safe after PlanId/ExpiresAtUtc are dropped.
            migrationBuilder.Sql(DynamicSql("""
                -- Backfill a Subscription row for any Active/Suspended tenant that lacks one.
                INSERT INTO [Subscriptions] ([Id], [TenantId], [PlanId], [Status], [StartsAtUtc], [ExpiresAtUtc], [PaymentReference], [SuspendedReason])
                SELECT
                    NEWID(),
                    t.[Id],
                    t.[PlanId],
                    CASE WHEN t.[Status] = N'Suspended' THEN N'Suspended' ELSE N'Active' END,
                    t.[CreatedAtUtc],
                    ISNULL(t.[ExpiresAtUtc], DATEADD(YEAR, 1, t.[CreatedAtUtc])),
                    N'MIGRATED',
                    CASE WHEN t.[Status] = N'Suspended' THEN N'Migrated from tenant suspension.' ELSE NULL END
                FROM [Tenants] t
                WHERE t.[Status] IN (N'Active', N'Suspended')
                  AND NOT EXISTS (
                      SELECT 1 FROM [Subscriptions] s WHERE s.[TenantId] = t.[Id]
                  );

                -- Move tenant-level Suspended state onto the tenant's latest non-replaced subscription.
                WITH latest_sub AS (
                    SELECT
                        s.[Id],
                        s.[TenantId],
                        ROW_NUMBER() OVER (
                            PARTITION BY s.[TenantId]
                            ORDER BY CASE WHEN s.[Status] = N'Replaced' THEN 1 ELSE 0 END, s.[StartsAtUtc] DESC, s.[Id] DESC
                        ) AS rn
                    FROM [Subscriptions] s
                )
                UPDATE s
                SET s.[Status] = N'Suspended',
                    s.[SuspendedReason] = ISNULL(NULLIF(LTRIM(RTRIM(s.[SuspendedReason])), N''), N'Migrated from tenant suspension.')
                FROM [Subscriptions] s
                INNER JOIN latest_sub ls ON ls.[Id] = s.[Id] AND ls.rn = 1
                INNER JOIN [Tenants] t ON t.[Id] = s.[TenantId]
                WHERE t.[Status] = N'Suspended'
                  AND s.[Status] <> N'Suspended';

                -- Tenant.Status now records workspace provisioning lifecycle only; suspended tenants keep Active databases.
                UPDATE [Tenants]
                SET [Status] = N'Active'
                WHERE [Status] = N'Suspended';

                -- Phase 2: Preflight integrity before adding M-02 FK and filtered unique indexes on TenantRegistrations.
                UPDATE [TenantRegistrations]
                SET [Email] = LOWER(LTRIM(RTRIM([Email])))
                WHERE [Status] = N'Pending';

                -- Never hard-delete history: supersede any duplicate Pending registration for the same email.
                WITH duplicate_pending AS (
                    SELECT
                        [Id],
                        ROW_NUMBER() OVER (PARTITION BY [Email] ORDER BY [SubmittedAtUtc] DESC, [Id] DESC) AS rn
                    FROM [TenantRegistrations]
                    WHERE [Status] = N'Pending'
                )
                UPDATE r
                SET r.[Status] = N'Rejected',
                    r.[RejectionReason] = ISNULL(r.[RejectionReason], N'Superseded by newer pending registration during 3NF migration.'),
                    r.[ReviewedAtUtc] = ISNULL(r.[ReviewedAtUtc], SYSUTCDATETIME())
                FROM [TenantRegistrations] r
                INNER JOIN duplicate_pending d ON d.[Id] = r.[Id]
                WHERE d.rn > 1;

                -- Ensure at most one registration references each TenantId before creating UX_TenantRegistrations_TenantId.
                WITH duplicate_tenant AS (
                    SELECT
                        [Id],
                        ROW_NUMBER() OVER (
                            PARTITION BY [TenantId]
                            ORDER BY CASE WHEN [Status] = N'Approved' THEN 0 ELSE 1 END, [SubmittedAtUtc] DESC, [Id] DESC
                        ) AS rn
                    FROM [TenantRegistrations]
                    WHERE [TenantId] IS NOT NULL
                )
                UPDATE r
                SET r.[TenantId] = NULL
                FROM [TenantRegistrations] r
                INNER JOIN duplicate_tenant d ON d.[Id] = r.[Id]
                WHERE d.rn > 1;

                -- Clear any dangling ReviewedByUserId that does not point to an existing AspNetUsers row.
                UPDATE r
                SET r.[ReviewedByUserId] = NULL
                FROM [TenantRegistrations] r
                WHERE r.[ReviewedByUserId] IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM [AspNetUsers] u WHERE u.[Id] = r.[ReviewedByUserId]);
                """));

            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Plans_PlanId",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_PlanId",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_TenantRegistrations_TenantId",
                table: "TenantRegistrations");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PlanId",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_TenantRegistrations_ReviewedByUserId",
                table: "TenantRegistrations",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_TenantRegistrations_PendingEmail",
                table: "TenantRegistrations",
                column: "Email",
                unique: true,
                filter: "[Status] = N'Pending'");

            migrationBuilder.CreateIndex(
                name: "UX_TenantRegistrations_TenantId",
                table: "TenantRegistrations",
                column: "TenantId",
                unique: true,
                filter: "[TenantId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_TenantRegistrations_AspNetUsers_ReviewedByUserId",
                table: "TenantRegistrations",
                column: "ReviewedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TenantRegistrations_AspNetUsers_ReviewedByUserId",
                table: "TenantRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_TenantRegistrations_ReviewedByUserId",
                table: "TenantRegistrations");

            migrationBuilder.DropIndex(
                name: "UX_TenantRegistrations_PendingEmail",
                table: "TenantRegistrations");

            migrationBuilder.DropIndex(
                name: "UX_TenantRegistrations_TenantId",
                table: "TenantRegistrations");

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "Tenants",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PlanId",
                table: "Tenants",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_PlanId",
                table: "Tenants",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantRegistrations_TenantId",
                table: "TenantRegistrations",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Plans_PlanId",
                table: "Tenants",
                column: "PlanId",
                principalTable: "Plans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        private static string DynamicSql(string sql) =>
            $"EXEC sp_executesql N'{sql.Replace("'", "''")}';";
    }
}
