using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class ChequeBankDirectory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BankId",
                schema: "fin",
                table: "Cheques",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Banks",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Banks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_BankId",
                schema: "fin",
                table: "Cheques",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_Banks_Code",
                schema: "fin",
                table: "Banks",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Banks_DisplayOrder",
                schema: "fin",
                table: "Banks",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_Banks_Name",
                schema: "fin",
                table: "Banks",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Cheques_Banks_BankId",
                schema: "fin",
                table: "Cheques",
                column: "BankId",
                principalSchema: "fin",
                principalTable: "Banks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheques_Banks_BankId",
                schema: "fin",
                table: "Cheques");

            migrationBuilder.DropTable(
                name: "Banks",
                schema: "fin");

            migrationBuilder.DropIndex(
                name: "IX_Cheques_BankId",
                schema: "fin",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "BankId",
                schema: "fin",
                table: "Cheques");
        }
    }
}
