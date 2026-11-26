using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonalDashboardLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DashboardLinksJson",
                schema: "plt",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DashboardLinksJson",
                schema: "plt",
                table: "AspNetUsers");
        }
    }
}
