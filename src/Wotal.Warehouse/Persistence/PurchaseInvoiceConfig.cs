using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class PurchaseInvoiceConfig : IEntityTypeConfiguration<PurchaseInvoice>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoice> b)
    {
        b.ToTable("PurchaseInvoices", "wh");
        b.Property(x => x.EstimatedFreight).HasPrecision(18, 0).HasDefaultValue(0m);
        b.Property(x => x.DriverName).HasMaxLength(120);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.TaxToman).HasPrecision(18, 0).HasDefaultValue(0m);
        b.Ignore(x => x.PayableToman);
        b.Property(x => x.Date).HasColumnType("date");
        b.Property(x => x.Code).HasMaxLength(20);
        b.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Code }).IsUnique();
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Voucher).WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseInvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PurchaseInvoiceLineConfig : IEntityTypeConfiguration<PurchaseInvoiceLine>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoiceLine> b)
    {
        b.ToTable("PurchaseInvoiceLines", "wh");
        b.Property(x => x.Quantity).HasPrecision(12,3);
        b.Property(x => x.Received).HasPrecision(12,3);
        b.Property(x => x.UnitCost).HasPrecision(12,0);
        b.HasIndex(x => new { x.PurchaseInvoiceId, x.ItemId }).IsUnique();
        b.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}
