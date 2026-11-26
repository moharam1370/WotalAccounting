using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingSourceIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SourceEvent",
                schema: "fin",
                table: "Vouchers",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceModule",
                schema: "fin",
                table: "Vouchers",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceRecordId",
                schema: "fin",
                table: "Vouchers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Vouchers_SourceEvent_Active",
                schema: "fin",
                table: "Vouchers",
                columns: new[] { "CompanyId", "SourceModule", "SourceEvent", "SourceRecordId" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [SourceModule] IS NOT NULL AND [SourceEvent] IS NOT NULL AND [SourceRecordId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Vouchers_SourceEvent_Active",
                schema: "fin",
                table: "Vouchers");

            migrationBuilder.DropColumn(
                name: "SourceEvent",
                schema: "fin",
                table: "Vouchers");

            migrationBuilder.DropColumn(
                name: "SourceModule",
                schema: "fin",
                table: "Vouchers");

            migrationBuilder.DropColumn(
                name: "SourceRecordId",
                schema: "fin",
                table: "Vouchers");
        }
    }
}
