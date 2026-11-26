using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class CompanyScopedPersons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Roles",
                schema: "plt",
                table: "Person");

            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "plt",
                table: "Person",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "plt",
                table: "Person",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalNationalId",
                schema: "plt",
                table: "Person",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "plt",
                table: "Person",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationNumber",
                schema: "plt",
                table: "Person",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PersonCompanyRole",
                schema: "plt",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Roles = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonCompanyRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonCompanyRole_Company_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "plt",
                        principalTable: "Company",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PersonCompanyRole_Person_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "plt",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Person_LegalNationalId",
                schema: "plt",
                table: "Person",
                column: "LegalNationalId",
                unique: true,
                filter: "[LegalNationalId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Person_NationalCode",
                schema: "plt",
                table: "Person",
                column: "NationalCode",
                unique: true,
                filter: "[NationalCode] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PersonCompanyRole_CompanyId_PersonId",
                schema: "plt",
                table: "PersonCompanyRole",
                columns: new[] { "CompanyId", "PersonId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PersonCompanyRole_PersonId",
                schema: "plt",
                table: "PersonCompanyRole",
                column: "PersonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PersonCompanyRole",
                schema: "plt");

            migrationBuilder.DropIndex(
                name: "IX_Person_LegalNationalId",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropIndex(
                name: "IX_Person_NationalCode",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Address",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "LegalNationalId",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Phone",
                schema: "plt",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "RegistrationNumber",
                schema: "plt",
                table: "Person");

            migrationBuilder.AddColumn<int>(
                name: "Roles",
                schema: "plt",
                table: "Person",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
