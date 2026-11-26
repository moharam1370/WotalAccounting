using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>
/// ماهیت حساب؛ این فیلد صرفاً ویژگی کدینگ است و هنوز سند مالی ثبت نمی‌کند.
/// </summary>
public enum AccountNature
{
    Debit = 1,
    Credit = 2,
    Both = 3
}

/// <summary>
/// کدینگ حساب‌ها مستقل در هر شرکت؛ برای سادگی یک جدول با والد اختیاری دارد.
/// در این مرحله سطح‌های گروه/کل/معین اجباری نشده‌اند.
/// </summary>
public sealed class AccountingAccount : Entity, ICompanyScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Guid? ParentId { get; set; }
    public AccountingAccount? Parent { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<AccountingAccountUsage> Usages { get; } = [];
    public AccountNature Nature { get; set; } = AccountNature.Debit;
    public bool IsActive { get; set; } = true;
}
