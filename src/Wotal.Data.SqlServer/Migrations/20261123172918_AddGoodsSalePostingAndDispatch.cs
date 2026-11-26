using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddGoodsSalePostingAndDispatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InvoiceDate",
                schema: "wh",
                table: "GoodsSales",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VoucherId",
                schema: "wh",
                table: "GoodsSales",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockIssues_GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues",
                column: "GoodsSaleLineId");

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSales_VoucherId",
                schema: "wh",
                table: "GoodsSales",
                column: "VoucherId");

            migrationBuilder.AddForeignKey(
                name: "FK_GoodsSales_Vouchers_VoucherId",
                schema: "wh",
                table: "GoodsSales",
                column: "VoucherId",
                principalSchema: "fin",
                principalTable: "Vouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockIssues_GoodsSaleLines_GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues",
                column: "GoodsSaleLineId",
                principalSchema: "wh",
                principalTable: "GoodsSaleLines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GoodsSales_Vouchers_VoucherId",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropForeignKey(
                name: "FK_StockIssues_GoodsSaleLines_GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropIndex(
                name: "IX_StockIssues_GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropIndex(
                name: "IX_GoodsSales_VoucherId",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "GoodsSaleLineId",
                schema: "wh",
                table: "StockIssues");

            migrationBuilder.DropColumn(
                name: "InvoiceDate",
                schema: "wh",
                table: "GoodsSales");

            migrationBuilder.DropColumn(
                name: "VoucherId",
                schema: "wh",
                table: "GoodsSales");
        }
    }
}
