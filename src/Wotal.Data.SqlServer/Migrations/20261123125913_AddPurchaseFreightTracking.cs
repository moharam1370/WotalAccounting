using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseFreightTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockReceipts_Person_CarrierId",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropIndex(
                name: "IX_StockReceipts_CarrierId",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.AddColumn<string>(
                name: "DriverName",
                schema: "wh",
                table: "StockReceipts",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FreightConfirmedBy",
                schema: "wh",
                table: "StockReceipts",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FreightPaidAtUtc",
                schema: "wh",
                table: "StockReceipts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DriverName",
                schema: "wh",
                table: "PurchaseInvoices",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedFreight",
                schema: "wh",
                table: "PurchaseInvoices",
                type: "decimal(18,0)",
                precision: 18,
                scale: 0,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DriverName",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropColumn(
                name: "FreightConfirmedBy",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropColumn(
                name: "FreightPaidAtUtc",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropColumn(
                name: "DriverName",
                schema: "wh",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "EstimatedFreight",
                schema: "wh",
                table: "PurchaseInvoices");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_CarrierId",
                schema: "wh",
                table: "StockReceipts",
                column: "CarrierId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockReceipts_Person_CarrierId",
                schema: "wh",
                table: "StockReceipts",
                column: "CarrierId",
                principalSchema: "plt",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
