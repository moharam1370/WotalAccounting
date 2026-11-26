using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseReceiptFreight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CarrierId",
                schema: "wh",
                table: "StockReceipts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FreightToman",
                schema: "wh",
                table: "StockReceipts",
                type: "decimal(18,0)",
                precision: 18,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockReceipts_Person_CarrierId",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropIndex(
                name: "IX_StockReceipts_CarrierId",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropColumn(
                name: "CarrierId",
                schema: "wh",
                table: "StockReceipts");

            migrationBuilder.DropColumn(
                name: "FreightToman",
                schema: "wh",
                table: "StockReceipts");
        }
    }
}
