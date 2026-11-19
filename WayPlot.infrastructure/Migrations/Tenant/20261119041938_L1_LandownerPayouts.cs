using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class L1_LandownerPayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecordedByStaffId",
                table: "LandownerPayouts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LandownerPayouts_RecordedByStaffId",
                table: "LandownerPayouts",
                column: "RecordedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Deals_TerminatedByStaffId",
                table: "Deals",
                column: "TerminatedByStaffId");

            // Deterministic preflight plan: stop without changing rows if orphan values exist.
            // The operator fixes the affected Deals rows, then reruns the migration.
            migrationBuilder.Sql("""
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
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_Deals_Staffs_TerminatedByStaffId",
                table: "Deals",
                column: "TerminatedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LandownerPayouts_Staffs_RecordedByStaffId",
                table: "LandownerPayouts",
                column: "RecordedByStaffId",
                principalTable: "Staffs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Deals_Staffs_TerminatedByStaffId",
                table: "Deals");

            migrationBuilder.DropForeignKey(
                name: "FK_LandownerPayouts_Staffs_RecordedByStaffId",
                table: "LandownerPayouts");

            migrationBuilder.DropIndex(
                name: "IX_LandownerPayouts_RecordedByStaffId",
                table: "LandownerPayouts");

            migrationBuilder.DropIndex(
                name: "IX_Deals_TerminatedByStaffId",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "RecordedByStaffId",
                table: "LandownerPayouts");
        }
    }
}
