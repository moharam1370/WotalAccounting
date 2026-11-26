using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AllowReuseOfDeletedSaleServiceTitles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SaleCatalogServices_CompanyId_Title",
                schema: "wh",
                table: "SaleCatalogServices");

            migrationBuilder.CreateIndex(
                name: "IX_SaleCatalogServices_CompanyId_Title",
                schema: "wh",
                table: "SaleCatalogServices",
                columns: new[] { "CompanyId", "Title" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SaleCatalogServices_CompanyId_Title",
                schema: "wh",
                table: "SaleCatalogServices");

            migrationBuilder.CreateIndex(
                name: "IX_SaleCatalogServices_CompanyId_Title",
                schema: "wh",
                table: "SaleCatalogServices",
                columns: new[] { "CompanyId", "Title" },
                unique: true);
        }
    }
}
