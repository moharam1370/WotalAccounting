using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class InvoiceChequeAllocationConfig : IEntityTypeConfiguration<InvoiceChequeAllocation>
{
    public void Configure(EntityTypeBuilder<InvoiceChequeAllocation> b)
    {
        b.ToTable("InvoiceChequeAllocations", "fin", t => t.HasCheckConstraint("CK_InvoiceChequeAllocation_Target",
            "[Amount] > 0 AND (([SaleId] IS NULL AND [PurchaseId] IS NOT NULL) OR ([SaleId] IS NOT NULL AND [PurchaseId] IS NULL))"));
        b.Property(x => x.Amount).HasPrecision(20, 0);
        b.HasOne(x => x.Cheque).WithMany().HasForeignKey(x => x.ChequeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<GoodsSale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PurchaseInvoice>().WithMany().HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ChequeId, x.SaleId }).IsUnique().HasFilter("[SaleId] IS NOT NULL AND [IsDeleted] = 0");
        b.HasIndex(x => new { x.ChequeId, x.PurchaseId }).IsUnique().HasFilter("[PurchaseId] IS NOT NULL AND [IsDeleted] = 0");
    }
}
