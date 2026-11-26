using Microsoft.AspNetCore.Identity;
using Wotal.SharedKernel;

namespace Wotal.Platform.Domain;

public class AppUser : IdentityUser<Guid>
{
    public string? DashboardLinksJson { get; set; }
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    // لینک اختیاری به بانک مرکزی اشخاص؛ کاربر مدیریتی می‌تواند بدون شخص باشد.
    public Guid? PersonId { get; set; }
    public Person? Person { get; set; }
}

public class AppRole : IdentityRole<Guid> { }

public class Company : Entity, INumericCoded
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public class FiscalYear : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsClosed { get; set; }
}

// نقش‌ها برای نمایش و دسته‌بندی؛ مجوز مشاهده اسناد از این نقش‌ها استنتاج نمی‌شود.
[Flags]
public enum PersonRoles { None = 0, Customer = 1, Supplier = 2, Employee = 4 }
public enum PersonKind { Natural = 1, Legal = 2 }

// اشخاص مشترک بین شرکت‌ها؛ دسترسی هر سند همچنان باید با شرکت و مالکیت کنترل شود.
public class Person : Entity, INumericCoded
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? NationalCode { get; set; }
    public string? Mobile { get; set; }
    public PersonKind Kind { get; set; } = PersonKind.Natural;
    // مشخصات هویتی برای همه شرکت‌ها یکسان است؛ نقش‌ها در PersonCompanyRole نگهداری می‌شوند.
    public string? LegalNationalId { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
}


// هر شخص در هر شرکت می‌تواند چند نقش تجاری مستقل داشته باشد.
// این نقش‌ها مجوز دسترسی به اسناد یا اطلاعات مالی نیستند.
public class PersonCompanyRole : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid PersonId { get; set; }
    public Person Person { get; set; } = null!;
    public PersonRoles Roles { get; set; } = PersonRoles.None;
}

// ارتباط کانال فقط با شخص ثبت‌شده ایجاد می‌شود؛ بات اجازه ایجاد Person ندارد.
// مقدار ExternalUserId تنها پس از تأیید داده‌های معتبر کانال و شماره ذخیره می‌شود.
public class PersonChannelLink : Entity
{
    public Guid PersonId { get; set; }
    public Person Person { get; set; } = null!;
    public string Provider { get; set; } = ""; // Telegram, Bale, Eitaa
    public string ExternalUserId { get; set; } = "";
    public string? VerifiedPhone { get; set; }
    public DateTime VerifiedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}
