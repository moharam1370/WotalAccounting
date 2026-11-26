using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceChequeVoucherConfig : IEntityTypeConfiguration<FinanceChequeVoucher>
{
    public void Configure(EntityTypeBuilder<FinanceChequeVoucher> b)
    {
        b.ToTable("ChequeVouchers", "fin");
        b.Property(x => x.Event).HasConversion<int>();
        b.Property(x => x.EventDate).HasColumnType("date");
        b.Property(x => x.AmountToman).HasPrecision(20, 0);
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Cheque).WithMany().HasForeignKey(x => x.ChequeId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Voucher).WithMany().HasForeignKey(x => x.VoucherId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.BankAccount).WithMany().HasForeignKey(x => x.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        // IsDeleted در تمام Entity ها مشترک است؛ حذف پیش‌نویس اجازه ثبت مجدد رویداد را می‌دهد.
        b.HasIndex(x => new { x.ChequeId, x.Event }).IsUnique().HasFilter("[IsDeleted] = 0");
        b.HasIndex(x => x.VoucherId).IsUnique().HasFilter("[IsDeleted] = 0");
        b.HasIndex(x => new { x.CompanyId, x.EventDate });
        b.HasIndex(x => x.BankAccountId);
    }
}
