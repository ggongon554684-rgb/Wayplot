using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WayPlot.infrastructure.Migrations.Master
{
    /// <inheritdoc />
    public partial class AddTenantRegistrationPaymentProof : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PaymentProofImage",
                table: "TenantRegistrations",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentProofFileName",
                table: "TenantRegistrations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentProofContentType",
                table: "TenantRegistrations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentProofImage",
                table: "TenantRegistrations");

            migrationBuilder.DropColumn(
                name: "PaymentProofFileName",
                table: "TenantRegistrations");

            migrationBuilder.DropColumn(
                name: "PaymentProofContentType",
                table: "TenantRegistrations");
        }
    }
}
