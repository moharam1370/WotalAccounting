using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class AccountingVoucherConfig : IEntityTypeConfiguration<AccountingVoucher>
{
    public void Configure(EntityTypeBuilder<AccountingVoucher> b)
    {
        b.ToTable("Vouchers", "fin");
        b.Property(x => x.Number).HasMaxLength(20).IsRequired();
        b.Property(x => x.DocumentDate).HasColumnType("date");
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.SourceModule).HasMaxLength(40);
        b.Property(x => x.SourceEvent).HasMaxLength(40);
        b.Property(x => x.Status).HasConversion<int>();
        // حتی در صورت حذف نرم، شماره سند نباید دوباره تخصیص یابد.
        b.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Number }).IsUnique();
        // سندهای دستی منشأ ندارند و مشمول این قاعده نیستند؛ سندهای سامانه‌ای
        // برای هر رویداد واقعی دقیقاً یک سند فعال خواهند داشت (حتی با درخواست هم‌زمان).
        b.HasIndex(x => new { x.CompanyId, x.SourceModule, x.SourceEvent, x.SourceRecordId })
            .IsUnique().HasDatabaseName("UX_Vouchers_SourceEvent_Active")
            .HasFilter("[IsDeleted] = 0 AND [SourceModule] IS NOT NULL AND [SourceEvent] IS NOT NULL AND [SourceRecordId] IS NOT NULL");
        b.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.DocumentDate });
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines).WithOne(x => x.Voucher)
            .HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AccountingVoucherLineConfig : IEntityTypeConfiguration<AccountingVoucherLine>
{
    public void Configure(EntityTypeBuilder<AccountingVoucherLine> b)
    {
        b.ToTable("VoucherLines", "fin");
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Debit).HasPrecision(20, 2);
        b.Property(x => x.Credit).HasPrecision(20, 2);
        b.HasIndex(x => new { x.VoucherId, x.RowNumber });
        b.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
