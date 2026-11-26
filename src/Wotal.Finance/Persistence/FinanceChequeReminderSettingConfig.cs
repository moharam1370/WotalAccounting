using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;

namespace Wotal.Finance.Persistence;

public sealed class FinanceChequeReminderSettingConfig : IEntityTypeConfiguration<FinanceChequeReminderSetting>
{
    public void Configure(EntityTypeBuilder<FinanceChequeReminderSetting> b)
    {
        b.ToTable("ChequeReminderSettings", "fin");
        b.Property(x => x.DaysBefore).HasMaxLength(80).IsRequired();
        b.HasIndex(x => x.CompanyId).IsUnique();
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
