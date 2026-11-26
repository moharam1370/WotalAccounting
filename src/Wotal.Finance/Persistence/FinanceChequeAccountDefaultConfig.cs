using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceChequeAccountDefaultConfig : IEntityTypeConfiguration<FinanceChequeAccountDefault>
{
    public void Configure(EntityTypeBuilder<FinanceChequeAccountDefault> b)
    {
        b.ToTable("ChequeAccountDefaults", "fin");
        b.Property(x => x.Direction).HasConversion<int>();
        b.Property(x => x.Event).HasConversion<int>();
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AccountingAccount>().WithMany().HasForeignKey(x => x.DebitAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AccountingAccount>().WithMany().HasForeignKey(x => x.CreditAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        // حذف نرم رکورد قبلی نباید مانع تعریف مجدد آن تنظیم شود.
        b.HasIndex(x => new { x.CompanyId, x.Direction, x.Event })
            .IsUnique().HasFilter("[IsDeleted] = 0");
    }
}
