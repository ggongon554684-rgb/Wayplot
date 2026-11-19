using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class L2_Documents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // If existing Documents rows violate the target rule, the migration stops without changing them.
            // Operators repair those rows using docs/sql/l2_checks.sql, then rerun the migration.
            migrationBuilder.Sql("""
                DECLARE @violatingCount bigint;
                SELECT @violatingCount = COUNT_BIG(*)
                FROM [Documents]
                WHERE ([DealId] IS NULL AND [ParcelId] IS NULL)
                   OR ([DealId] IS NOT NULL AND [ParcelId] IS NOT NULL);
                IF @violatingCount > 0
                BEGIN
                    DECLARE @message nvarchar(2048);
                    SET @message = CONCAT(
                        N'L2_Documents blocked: Documents contains ',
                        @violatingCount,
                        N' row(s) that do not reference exactly one deal or parcel. Correct the rows and rerun.');
                    ;THROW 51000, @message, 1;
                END;
                """);

            migrationBuilder.CreateTable(
                name: "DocumentData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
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
                    table.PrimaryKey("PK_DocumentData", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentData_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Documents_ExactlyOneTarget",
                table: "Documents",
                sql: "([DealId] IS NOT NULL AND [ParcelId] IS NULL) OR ([DealId] IS NULL AND [ParcelId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentData_DocumentId",
                table: "DocumentData",
                column: "DocumentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentData");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Documents_ExactlyOneTarget",
                table: "Documents");
        }
    }
}
