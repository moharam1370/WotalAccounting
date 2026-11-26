using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class GoodsSaleConfig : IEntityTypeConfiguration<GoodsSale>
{
    public void Configure(EntityTypeBuilder<GoodsSale> b)
    {
        b.ToTable("GoodsSales", "wh");
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.TaxToman).HasPrecision(18, 0).HasDefaultValue(0m);
        b.HasOne<Wotal.Finance.Domain.AccountingVoucher>().WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
        b.Ignore(x => x.PayableToman);
        b.Property(x => x.ServiceTitle).HasMaxLength(150);
        b.Property(x => x.ServiceFee).HasPrecision(18, 0).HasDefaultValue(0m);
        b.Property(x => x.Freight).HasPrecision(18, 0).HasDefaultValue(0m);
        b.Property(x => x.Discount).HasPrecision(18, 0).HasDefaultValue(0m);
        b.HasOne<SaleCatalogService>().WithMany().HasForeignKey(x => x.CatalogServiceId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Date).HasColumnType("date");
        b.Property(x => x.Code).HasMaxLength(20);
        b.Property<decimal>("NumericCode").HasPrecision(20, 0).HasComputedColumnSql("CONVERT(decimal(20,0), [Code])", stored: true);
        b.HasIndex("CompanyId", "FiscalYearId", "NumericCode").IsUnique();
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.GoodsSaleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GoodsSaleLineConfig : IEntityTypeConfiguration<GoodsSaleLine>
{
    public void Configure(EntityTypeBuilder<GoodsSaleLine> b)
    {
        b.ToTable("GoodsSaleLines", "wh", t => t.HasCheckConstraint("CK_GoodsSaleLines_Subject",
            "([ItemId] IS NOT NULL AND [ServiceDescription] IS NULL) OR ([ItemId] IS NULL AND [ServiceDescription] IS NOT NULL AND LEN(LTRIM(RTRIM([ServiceDescription]))) > 0)"));
        b.Ignore(x => x.DisplayName);
        b.Property(x => x.ServiceDescription).HasMaxLength(300);
        b.Property(x => x.Quantity).HasPrecision(12,3);
        b.Property(x => x.UnitCost).HasPrecision(12,0);
        b.HasIndex(x => new { x.GoodsSaleId, x.ItemId }).IsUnique().HasFilter("[ItemId] IS NOT NULL");
        b.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SaleCatalogServiceConfig : IEntityTypeConfiguration<SaleCatalogService>
{
    public void Configure(EntityTypeBuilder<SaleCatalogService> b)
    {
        b.ToTable("SaleCatalogServices", "wh");
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.Fee).HasPrecision(18, 0);
        b.HasIndex(x => new { x.CompanyId, x.Title }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}
