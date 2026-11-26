using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class UnifiedSaleLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GoodsSaleLines_GoodsSaleId_ItemId",
                schema: "wh",
                table: "GoodsSaleLines");

            migrationBuilder.AlterColumn<Guid>(
                name: "ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "ServiceDescription",
                schema: "wh",
                table: "GoodsSaleLines",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSaleLines_GoodsSaleId_ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                columns: new[] { "GoodsSaleId", "ItemId" },
                unique: true,
                filter: "[ItemId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoodsSaleLines_Subject",
                schema: "wh",
                table: "GoodsSaleLines",
                sql: "([ItemId] IS NOT NULL AND [ServiceDescription] IS NULL) OR ([ItemId] IS NULL AND [ServiceDescription] IS NOT NULL AND LEN(LTRIM(RTRIM([ServiceDescription]))) > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GoodsSaleLines_GoodsSaleId_ItemId",
                schema: "wh",
                table: "GoodsSaleLines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoodsSaleLines_Subject",
                schema: "wh",
                table: "GoodsSaleLines");

            migrationBuilder.DropColumn(
                name: "ServiceDescription",
                schema: "wh",
                table: "GoodsSaleLines");

            migrationBuilder.AlterColumn<Guid>(
                name: "ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoodsSaleLines_GoodsSaleId_ItemId",
                schema: "wh",
                table: "GoodsSaleLines",
                columns: new[] { "GoodsSaleId", "ItemId" },
                unique: true);
        }
    }
}
