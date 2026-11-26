using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleQuoteHeaderCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CatalogServiceId",
                schema: "wh",
                table: "GoodsSales",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Discount",
                schema: "wh",
                table: "GoodsSales",
                type: "decimal(18,0)",
                precision: 18,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Freight",
                schema: "wh",
                table: "GoodsSales",
                type: "decimal(18,0)",
                precision: 18,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ServiceFee",
                schema: "wh",
                table: "GoodsSales",
                type: "decimal(18,0)",
                precision: 18,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ServiceTitle",
                schema: "wh",
                table: "GoodsSales",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SaleCatalogServices",
                schema: "wh",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Fee = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleCatalogServices", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSales_CatalogServiceId",
                schema: "wh",
                table: "GoodsSales",
                column: "CatalogServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleCatalogServices_CompanyId_Title",
                schema: "wh",
                table: "SaleCatalogServices",
                columns: new[] { "CompanyId", "Title" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_GoodsSales_SaleCatalogServices_CatalogServiceId",
                schema: "wh",
                table: "GoodsSales",
                column: "CatalogServiceId",
                principalSchema: "wh",
                principalTable: "SaleCatalogServices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GoodsSales_SaleCatalogServices_CatalogServiceId",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropTable(
                name: "SaleCatalogServices",
                schema: "wh");

            migrationBuilder.DropIndex(
                name: "IX_GoodsSales_CatalogServiceId",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "CatalogServiceId",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "Discount",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "Freight",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "ServiceFee",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "ServiceTitle",
                schema: "wh",
                table: "GoodsSales");
        }
    }
}
