using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class CampaignRedesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaselineMeasure",
                table: "Campaigns",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaselineSnapshot",
                table: "Campaigns",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GoalMetric",
                table: "Campaigns",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GoalTarget",
                table: "Campaigns",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GoalWindowDays",
                table: "Campaigns",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetricsSnapshotAtDelete",
                table: "Campaigns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ConsentEmailAtSelection",
                table: "CampaignAudience",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ConsentSmsAtSelection",
                table: "CampaignAudience",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ExcludedReason",
                table: "CampaignAudience",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SelectedAtUtc",
                table: "CampaignAudience",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Data plan, in order, all deterministic and all repeatable:
            // 1. An existing audience row was written by the save, which already required consent on
            //    the campaign's channel. The two new flags are recovered from that channel, so the
            //    record says what was true, and SelectedAtUtc is the stored consent snapshot.
            // 2. A campaign has one channel, so a person could only appear twice if the channel
            //    changed. Keep the newest row per person and soft-delete the rest, so the new unique
            //    index can be created without losing history.
            // 3. The unique index is then created.
            // Check before running on a real workspace:
            //   SELECT CampaignId, ContactId, COUNT(*) FROM CampaignAudience
            //   WHERE IsDeleted = 0 GROUP BY CampaignId, ContactId HAVING COUNT(*) > 1;
            //   SELECT COUNT(*) FROM CampaignAudience WHERE SelectedAtUtc < '2000-01-01';
            // The first query lists the rows step 2 will soft-delete; the second counts the rows
            // step 1 fills. Both should return nothing after this migration.
            migrationBuilder.Sql(
                "UPDATE [CampaignAudience] SET " +
                "[SelectedAtUtc] = ISNULL(NULLIF([ConsentSnapshotAtUtc], '0001-01-01T00:00:00'), SYSUTCDATETIME()), " +
                "[ConsentSmsAtSelection] = CASE WHEN [Channel] = N'Sms' THEN 1 ELSE 0 END, " +
                "[ConsentEmailAtSelection] = CASE WHEN [Channel] = N'Email' THEN 1 ELSE 0 END " +
                "WHERE [SelectedAtUtc] < '2000-01-01T00:00:00';");

            migrationBuilder.Sql(
                "WITH duplicates AS (" +
                " SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [CampaignId], [ContactId]" +
                " ORDER BY [UpdatedAtUtc] DESC, [Id] DESC) AS rn" +
                " FROM [CampaignAudience] WHERE [IsDeleted] = 0)" +
                " UPDATE a SET a.[IsDeleted] = 1, a.[UpdatedAtUtc] = SYSUTCDATETIME()" +
                " FROM [CampaignAudience] a JOIN duplicates d ON d.[Id] = a.[Id] WHERE d.rn > 1;");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_GoalMetric_MarkedSentAtUtc",
                table: "Campaigns",
                columns: new[] { "GoalMetric", "MarkedSentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_CampaignAudience_Campaign_Contact",
                table: "CampaignAudience",
                columns: new[] { "CampaignId", "ContactId" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Campaigns_GoalMetric_MarkedSentAtUtc",
                table: "Campaigns");

            migrationBuilder.DropIndex(
                name: "UX_CampaignAudience_Campaign_Contact",
                table: "CampaignAudience");

            migrationBuilder.DropColumn(
                name: "BaselineMeasure",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "BaselineSnapshot",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "GoalMetric",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "GoalTarget",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "GoalWindowDays",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "MetricsSnapshotAtDelete",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "ConsentEmailAtSelection",
                table: "CampaignAudience");

            migrationBuilder.DropColumn(
                name: "ConsentSmsAtSelection",
                table: "CampaignAudience");

            migrationBuilder.DropColumn(
                name: "ExcludedReason",
                table: "CampaignAudience");

            migrationBuilder.DropColumn(
                name: "SelectedAtUtc",
                table: "CampaignAudience");
        }
    }
}
