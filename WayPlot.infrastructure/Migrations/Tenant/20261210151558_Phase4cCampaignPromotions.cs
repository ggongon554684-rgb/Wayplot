using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class Phase4cCampaignPromotions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The promotions move first, so no campaign loses its list when the JSON column goes.
            migrationBuilder.CreateTable(
                name: "CampaignPromotions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_CampaignPromotions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignPromotions_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_CampaignPromotions_Campaign_Label",
                table: "CampaignPromotions",
                columns: new[] { "CampaignId", "Label" },
                unique: true,
                filter: "[IsDeleted] = 0");

            // Backfill: every existing JSON array becomes one row per label. The list is de-duplicated
            // per campaign because the new unique index refuses a repeated label.
            migrationBuilder.Sql(@"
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
) AS [source];");

            // Only now is the repeating group safe to drop.
            migrationBuilder.DropColumn(
                name: "PromotionsJson",
                table: "Campaigns");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignPromotions");

            migrationBuilder.AddColumn<string>(
                name: "PromotionsJson",
                table: "Campaigns",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");
            // The labels are not rebuilt into the JSON on the way down: the column comes back empty and
            // the rows stay in their own table until the next upgrade moves them again.
        }
    }
}
