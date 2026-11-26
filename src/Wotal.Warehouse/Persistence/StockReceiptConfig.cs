using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Platform.Domain;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class StockReceiptConfig : IEntityTypeConfiguration<StockReceipt>
{
    public void Configure(EntityTypeBuilder<StockReceipt> builder)
    {
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.ToTable("StockReceipts", "wh");
        builder.Property(x => x.FreightToman).HasPrecision(18, 0).HasDefaultValue(0m);
        builder.Property(x => x.DriverName).HasMaxLength(120);
        builder.Property(x => x.FreightConfirmedBy).HasMaxLength(256);
        builder.Property(x => x.FreightPaidAtUtc).IsConcurrencyToken();
        builder.Property(x => x.CancelledAtUtc).IsConcurrencyToken();
        builder.Property(x => x.Date).HasColumnType("date");
        builder.Property(x => x.Quantity).HasPrecision(12, 3);
        builder.Property(x => x.CancellationReason).HasMaxLength(StockReceipt.CancellationReasonMaxLength);
        builder.Property(x => x.CancelledBy).HasMaxLength(256);
        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property<decimal>("NumericCode").HasPrecision(20, 0)
            .HasComputedColumnSql("CONVERT(decimal(20,0), [Code])", stored: true);
        builder.HasIndex("CompanyId", "FiscalYearId", "NumericCode").IsUnique();

        builder.HasOne<FiscalYear>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.FiscalYearId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StorageWarehouse>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ItemId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
