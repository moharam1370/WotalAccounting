using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class WarehouseCatalogConfig :
    IEntityTypeConfiguration<StorageWarehouse>,
    IEntityTypeConfiguration<ItemCategory>,
    IEntityTypeConfiguration<StockUnit>,
    IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StorageWarehouse> builder) => ConfigureDefinition(builder, "Warehouses");

    public void Configure(EntityTypeBuilder<ItemCategory> builder) => ConfigureDefinition(builder, "ItemCategories");

    public void Configure(EntityTypeBuilder<StockUnit> builder) => ConfigureDefinition(builder, "StockUnits");

    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        ConfigureDefinition(builder, "StockItems");
        builder.HasOne<ItemCategory>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CategoryId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockUnit>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.UnitId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureDefinition<T>(EntityTypeBuilder<T> builder, string table)
        where T : Entity, IWarehouseDefinition
    {
        builder.ToTable(table, "wh");
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
