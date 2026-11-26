using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceChequeConfig : IEntityTypeConfiguration<FinanceCheque>
{
    public void Configure(EntityTypeBuilder<FinanceCheque> b)
    {
        b.ToTable("Cheques", "fin");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.ChequeNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.SayadiId).HasMaxLength(32);
        b.Property(x => x.BankName).HasMaxLength(150).IsRequired();
        b.HasOne(x => x.Bank).WithMany().HasForeignKey(x => x.BankId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.BankId);
        b.Property(x => x.BranchName).HasMaxLength(150);
        b.Property(x => x.AccountReference).HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Direction).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.AmountToman).HasPrecision(20, 0);
        b.Property(x => x.DocumentDate).HasColumnType("date");
        b.Property(x => x.DueDate).HasColumnType("date");
        b.Property(x => x.SettlementDate).HasColumnType("date");
        // کد داخلی حتی بعد از حذف نرم مجدداً تخصیص داده نمی‌شود.
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.Direction, x.DueDate });
        b.HasIndex(x => new { x.CompanyId, x.PersonId });
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Person).WithMany().HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
