using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceBankConfig : IEntityTypeConfiguration<FinanceBank>
{
    public void Configure(EntityTypeBuilder<FinanceBank> b)
    {
        b.ToTable("Banks", "fin");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.Name).IsUnique();
        b.HasIndex(x => x.DisplayOrder);
    }
}
