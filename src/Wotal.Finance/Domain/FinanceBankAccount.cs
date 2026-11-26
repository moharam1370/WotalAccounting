using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>
/// حساب بانکی متعلق به یک شرکت است و مستقل از سال مالی نگهداری می‌شود.
/// شماره حساب، کارت و شبا رشته هستند تا صفرهای ابتدایی حذف نشوند.
/// ماندهٔ مالی در این جدول ذخیره نمی‌شود.
/// </summary>
public sealed class FinanceBankAccount : Entity, ICompanyScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string Code { get; set; } = "";
    public Guid BankId { get; set; }
    public FinanceBank Bank { get; set; } = null!;
    public string AccountNumber { get; set; } = "";
    public string? Iban { get; set; }
    public string? CardNumber { get; set; }
    public string? Title { get; set; }
    public string? BranchName { get; set; }
    public bool IsActive { get; set; } = true;
}
