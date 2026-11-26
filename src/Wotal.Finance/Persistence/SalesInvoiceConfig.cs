using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class SalesInvoiceConfig : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> b)
    {
        b.ToTable("SalesInvoices", "fin");
        b.Property(x => x.Number).HasMaxLength(20).IsRequired();
        b.Property(x => x.ServiceDescription).HasMaxLength(300).IsRequired();
        b.Property(x => x.InvoiceDate).HasColumnType("date");
        b.Property(x => x.AmountToman).HasPrecision(20, 2);
        b.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Number }).IsUnique();
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Voucher).WithOne().HasForeignKey<SalesInvoice>(x => x.VoucherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
