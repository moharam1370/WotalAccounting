using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wotal.Data.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceChequeAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvoiceChequeAllocations",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChequeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PurchaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(20,0)", precision: 20, scale: 0, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceChequeAllocations", x => x.Id);
                    table.CheckConstraint("CK_InvoiceChequeAllocation_Target", "[Amount] > 0 AND (([SaleId] IS NULL AND [PurchaseId] IS NOT NULL) OR ([SaleId] IS NOT NULL AND [PurchaseId] IS NULL))");
                    table.ForeignKey(
                        name: "FK_InvoiceChequeAllocations_Cheques_ChequeId",
                        column: x => x.ChequeId,
                        principalSchema: "fin",
                        principalTable: "Cheques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoiceChequeAllocations_GoodsSales_SaleId",
                        column: x => x.SaleId,
                        principalSchema: "wh",
                        principalTable: "GoodsSales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoiceChequeAllocations_PurchaseInvoices_PurchaseId",
                        column: x => x.PurchaseId,
                        principalSchema: "wh",
                        principalTable: "PurchaseInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChequeAllocations_ChequeId_PurchaseId",
                schema: "fin",
                table: "InvoiceChequeAllocations",
                columns: new[] { "ChequeId", "PurchaseId" },
                unique: true,
                filter: "[PurchaseId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChequeAllocations_ChequeId_SaleId",
                schema: "fin",
                table: "InvoiceChequeAllocations",
                columns: new[] { "ChequeId", "SaleId" },
                unique: true,
                filter: "[SaleId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChequeAllocations_PurchaseId",
                schema: "fin",
                table: "InvoiceChequeAllocations",
                column: "PurchaseId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChequeAllocations_SaleId",
                schema: "fin",
                table: "InvoiceChequeAllocations",
                column: "SaleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvoiceChequeAllocations",
                schema: "fin");
        }
    }
}
