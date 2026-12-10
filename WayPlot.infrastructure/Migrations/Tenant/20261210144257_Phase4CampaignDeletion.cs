using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class Phase4CampaignDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "Campaigns",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByStaffId",
                table: "Campaigns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletionNote",
                table: "Campaigns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletionReason",
                table: "Campaigns",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginKpiKey",
                table: "Campaigns",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginRowKey",
                table: "Campaigns",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "Campaigns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "CampaignAudience",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ConsentSnapshotAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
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
                    table.PrimaryKey("PK_CampaignAudience", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignAudience_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignAudience_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_DeletedByStaffId",
                table: "Campaigns",
                column: "DeletedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_DeletionReason_DeletedAtUtc",
                table: "Campaigns",
                columns: new[] { "DeletionReason", "DeletedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignAudience_ContactId",
                table: "CampaignAudience",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "UX_CampaignAudience_Campaign_Contact_Channel",
                table: "CampaignAudience",
                columns: new[] { "CampaignId", "ContactId", "Channel" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Campaigns_Staffs_DeletedByStaffId",
                table: "Campaigns",
                column: "DeletedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Campaigns_Staffs_DeletedByStaffId",
                table: "Campaigns");

            migrationBuilder.DropTable(
                name: "CampaignAudience");

            migrationBuilder.DropIndex(
                name: "IX_Campaigns_DeletedByStaffId",
                table: "Campaigns");

            migrationBuilder.DropIndex(
                name: "IX_Campaigns_DeletionReason_DeletedAtUtc",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "DeletedByStaffId",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "DeletionNote",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "DeletionReason",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "OriginKpiKey",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "OriginRowKey",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "Campaigns");
        }
    }
}
