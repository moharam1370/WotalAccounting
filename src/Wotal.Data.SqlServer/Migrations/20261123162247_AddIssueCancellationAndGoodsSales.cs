using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddIssueCancellationAndGoodsSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                schema: "wh",
                table: "StockIssues",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                schema: "wh",
                table: "StockIssues",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledBy",
                schema: "wh",
                table: "StockIssues",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecipientId",
                schema: "wh",
                table: "StockIssues",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GoodsSales",
                schema: "wh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Formal = table.Column<bool>(type: "bit", nullable: false),
                    TaxToman = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false, defaultValue: 0m),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumericCode = table.Column<decimal>(type: "decimal(20,0)", precision: 20, scale: 0, nullable: false, computedColumnSql: "CONVERT(decimal(20,0), [Code])", stored: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoodsSales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoodsSales_Person_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "plt",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoodsSaleLines",
                schema: "wh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GoodsSaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(12,0)", precision: 12, scale: 0, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoodsSaleLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoodsSaleLines_GoodsSales_GoodsSaleId",
                        column: x => x.GoodsSaleId,
                        principalSchema: "wh",
                        principalTable: "GoodsSales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GoodsSaleLines_StockItems_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "wh",
                        principalTable: "StockItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockIssues_RecipientId",
                schema: "wh",
                table: "StockIssues",
                column: "RecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSaleLines_GoodsSaleId_ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                columns: new[] { "GoodsSaleId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSaleLines_ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSales_CompanyId_FiscalYearId_NumericCode",
                schema: "wh",
                table: "GoodsSales",
                columns: new[] { "CompanyId", "FiscalYearId", "NumericCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSales_CustomerId",
                schema: "wh",
                table: "GoodsSales",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockIssues_Person_RecipientId",
                schema: "wh",
                table: "StockIssues",
                column: "RecipientId",
                principalSchema: "plt",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockIssues_Person_RecipientId",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropTable(
                name: "GoodsSaleLines",
                schema: "wh");

            migrationBuilder.DropTable(
                name: "GoodsSales",
                schema: "wh");

            migrationBuilder.DropIndex(
                name: "IX_StockIssues_RecipientId",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropColumn(
                name: "CancelledBy",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropColumn(
                name: "RecipientId",
                schema: "wh",
                table: "StockIssues");
        }
    }
}
