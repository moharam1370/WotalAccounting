using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class AccountingAccountConfig : IEntityTypeConfiguration<AccountingAccount>
{
    public void Configure(EntityTypeBuilder<AccountingAccount> b)
    {
        b.ToTable("Accounts", "fin");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300);
        b.OwnsMany(x => x.Usages, usage =>
        {
            usage.ToTable("AccountUsages", "fin");
            usage.WithOwner().HasForeignKey("AccountId");
            usage.HasKey("AccountId", nameof(AccountingAccountUsage.Role));
        });
        b.Property(x => x.Nature).HasConversion<int>();

        // در هر شرکت، کد باید یکتا بماند (حتی اگر حساب به‌صورت نرم حذف شده باشد).
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.ParentId });
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
