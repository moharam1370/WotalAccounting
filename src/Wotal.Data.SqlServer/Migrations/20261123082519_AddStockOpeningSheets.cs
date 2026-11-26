using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddStockOpeningSheets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SheetId",
                schema: "wh",
                table: "StockOpenings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StockOpeningSheets",
                schema: "wh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockOpeningSheets", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockOpenings_SheetId",
                schema: "wh",
                table: "StockOpenings",
                column: "SheetId");

            migrationBuilder.CreateIndex(
                name: "IX_StockOpeningSheets_CompanyId_FiscalYearId_Number",
                schema: "wh",
                table: "StockOpeningSheets",
                columns: new[] { "CompanyId", "FiscalYearId", "Number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StockOpenings_StockOpeningSheets_SheetId",
                schema: "wh",
                table: "StockOpenings",
                column: "SheetId",
                principalSchema: "wh",
                principalTable: "StockOpeningSheets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockOpenings_StockOpeningSheets_SheetId",
                schema: "wh",
                table: "StockOpenings");

            migrationBuilder.DropTable(
                name: "StockOpeningSheets",
                schema: "wh");

            migrationBuilder.DropIndex(
                name: "IX_StockOpenings_SheetId",
                schema: "wh",
                table: "StockOpenings");

            migrationBuilder.DropColumn(
                name: "SheetId",
                schema: "wh",
                table: "StockOpenings");
        }
    }
}
