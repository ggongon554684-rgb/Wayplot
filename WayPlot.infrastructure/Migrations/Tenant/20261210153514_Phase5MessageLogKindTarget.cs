using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class Phase5MessageLogKindTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_MessageLogs_KindTarget",
                table: "MessageLogs",
                sql: "([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR ([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MessageLogs_KindTarget",
                table: "MessageLogs");
        }
    }
}
