using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddChequeAccountDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChequeAccountDefaults",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    Event = table.Column<int>(type: "int", nullable: false),
                    DebitAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreditAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChequeAccountDefaults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChequeAccountDefaults_Accounts_CreditAccountId",
                        column: x => x.CreditAccountId,
                        principalSchema: "fin",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChequeAccountDefaults_Accounts_DebitAccountId",
                        column: x => x.DebitAccountId,
                        principalSchema: "fin",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChequeAccountDefaults_Company_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "plt",
                        principalTable: "Company",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChequeAccountDefaults_CompanyId_Direction_Event",
                schema: "fin",
                table: "ChequeAccountDefaults",
                columns: new[] { "CompanyId", "Direction", "Event" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ChequeAccountDefaults_CreditAccountId",
                schema: "fin",
                table: "ChequeAccountDefaults",
                column: "CreditAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ChequeAccountDefaults_DebitAccountId",
                schema: "fin",
                table: "ChequeAccountDefaults",
                column: "DebitAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChequeAccountDefaults",
                schema: "fin");
        }
    }
}
