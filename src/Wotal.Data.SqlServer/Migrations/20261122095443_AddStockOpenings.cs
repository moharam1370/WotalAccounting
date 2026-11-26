using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddStockOpenings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Warehouses_CompanyId_Id",
                schema: "wh",
                table: "Warehouses",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_StockItems_CompanyId_Id",
                schema: "wh",
                table: "StockItems",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_FiscalYear_CompanyId_Id",
                schema: "plt",
                table: "FiscalYear",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateTable(
                name: "StockOpenings",
                schema: "wh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    UnitCostToman = table.Column<decimal>(type: "decimal(12,0)", precision: 12, scale: 0, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockOpenings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockOpenings_FiscalYear_CompanyId_FiscalYearId",
                        columns: x => new { x.CompanyId, x.FiscalYearId },
                        principalSchema: "plt",
                        principalTable: "FiscalYear",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockOpenings_StockItems_CompanyId_ItemId",
                        columns: x => new { x.CompanyId, x.ItemId },
                        principalSchema: "wh",
                        principalTable: "StockItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockOpenings_Warehouses_CompanyId_WarehouseId",
                        columns: x => new { x.CompanyId, x.WarehouseId },
                        principalSchema: "wh",
                        principalTable: "Warehouses",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockOpenings_CompanyId_FiscalYearId_WarehouseId_ItemId",
                schema: "wh",
                table: "StockOpenings",
                columns: new[] { "CompanyId", "FiscalYearId", "WarehouseId", "ItemId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_StockOpenings_CompanyId_ItemId",
                schema: "wh",
                table: "StockOpenings",
                columns: new[] { "CompanyId", "ItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockOpenings_CompanyId_WarehouseId",
                schema: "wh",
                table: "StockOpenings",
                columns: new[] { "CompanyId", "WarehouseId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockOpenings",
                schema: "wh");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Warehouses_CompanyId_Id",
                schema: "wh",
                table: "Warehouses");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_StockItems_CompanyId_Id",
                schema: "wh",
                table: "StockItems");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_FiscalYear_CompanyId_Id",
                schema: "plt",
                table: "FiscalYear");
        }
    }
}
