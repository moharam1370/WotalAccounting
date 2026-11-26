using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Platform.Domain;
using Microsoft.EntityFrameworkCore;
namespace Wotal.Platform.Persistence;

public class CompanyConfig : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public class FiscalYearConfig : IEntityTypeConfiguration<FiscalYear>
{
    public void Configure(EntityTypeBuilder<FiscalYear> b)
    {
        b.Property(x => x.Title).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.CompanyId, x.Title }).IsUnique();
    }
}

public class AppUserPersonConfig : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.HasOne(u => u.Person).WithMany().HasForeignKey(u => u.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(u => u.PersonId);
    }
}

public class PersonChannelLinkConfig : IEntityTypeConfiguration<PersonChannelLink>
{
    public void Configure(EntityTypeBuilder<PersonChannelLink> b)
    {
        b.Property(x => x.Provider).HasMaxLength(30).IsRequired();
        b.Property(x => x.ExternalUserId).HasMaxLength(120).IsRequired();
        b.Property(x => x.VerifiedPhone).HasMaxLength(20);
        b.HasIndex(x => new { x.Provider, x.ExternalUserId }).IsUnique();
        b.HasIndex(x => new { x.PersonId, x.Provider }).IsUnique();
        b.HasOne(x => x.Person).WithMany().HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PersonCompanyRoleConfig : IEntityTypeConfiguration<PersonCompanyRole>
{
    public void Configure(EntityTypeBuilder<PersonCompanyRole> b)
    {
        b.Property(x => x.Roles).HasConversion<int>();
        b.HasIndex(x => new { x.CompanyId, x.PersonId }).IsUnique()
            .HasFilter("[IsDeleted] = 0");
        b.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Person).WithMany().HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PersonConfig : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> b)
    {
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NationalCode).HasMaxLength(20);
        b.Property(x => x.Mobile).HasMaxLength(20);
        b.Property(x => x.Kind).HasConversion<int>();
        b.Property(x => x.LegalNationalId).HasMaxLength(11);
        b.Property(x => x.RegistrationNumber).HasMaxLength(40);
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.Email).HasMaxLength(200);
        b.Property(x => x.Address).HasMaxLength(1000);
        // NULL مجاز است؛ برای هر شناسه معتبر فقط یک شخص فعال در بانک مشترک وجود دارد.
        b.HasIndex(x => x.NationalCode).IsUnique()
            .HasFilter("[NationalCode] IS NOT NULL AND [IsDeleted] = 0");
        b.HasIndex(x => x.LegalNationalId).IsUnique()
            .HasFilter("[LegalNationalId] IS NOT NULL AND [IsDeleted] = 0");
        b.HasIndex(x => x.Code).IsUnique();
    }
}
