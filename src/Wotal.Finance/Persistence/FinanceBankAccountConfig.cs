using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceBankAccountConfig : IEntityTypeConfiguration<FinanceBankAccount>
{
    public void Configure(EntityTypeBuilder<FinanceBankAccount> b)
    {
        b.ToTable("BankAccounts", "fin");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.AccountNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.Iban).HasMaxLength(26);
        b.Property(x => x.CardNumber).HasMaxLength(16);
        b.Property(x => x.Title).HasMaxLength(120);
        b.Property(x => x.BranchName).HasMaxLength(150);
        b.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Bank).WithMany().HasForeignKey(x => x.BankId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.BankId, x.AccountNumber }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.IsActive });
    }
}
