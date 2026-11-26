using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Platform.Domain;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class StockOpeningConfig : IEntityTypeConfiguration<StockOpening>
{
    public void Configure(EntityTypeBuilder<StockOpening> builder)
    {
        builder.ToTable("StockOpenings", "wh");
        builder.Property(x => x.Date).HasColumnType("date");
        builder.Property(x => x.Quantity).HasPrecision(12, 3);
        builder.Property(x => x.UnitCostToman).HasPrecision(12, 0);
        builder.Ignore(x => x.TotalToman);
        builder.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.WarehouseId, x.ItemId })
            .IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<StockOpeningSheet>().WithMany()
            .HasForeignKey(x => x.SheetId).OnDelete(DeleteBehavior.Restrict);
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
