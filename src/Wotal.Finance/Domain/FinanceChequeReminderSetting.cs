using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>
/// تنظیمات یادآوری چک برای هر شرکت؛ مستقل از سال مالی و بدون ارتباط با سند حسابداری.
/// نبود این رکورد به معنی اعمال تنظیمات پیش‌فرض است.
/// </summary>
public sealed class FinanceChequeReminderSetting : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string DaysBefore { get; set; } = "7,3,1";
    public bool NotifyOnDueDate { get; set; } = true;
    public bool NotifyOverdue { get; set; } = true;
}
