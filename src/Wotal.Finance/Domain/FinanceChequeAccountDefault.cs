using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>
/// حساب‌های پیشنهادی برای رویداد چک در یک شرکت؛ فقط برای پرکردن اولیهٔ فرم.
/// این تنظیم هرگز سند حسابداری را قطعی یا حتی خودکار ایجاد نمی‌کند.
/// </summary>
public sealed class FinanceChequeAccountDefault : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public ChequeDirection Direction { get; set; }
    public ChequeVoucherEvent Event { get; set; }
    public Guid DebitAccountId { get; set; }
    public Guid CreditAccountId { get; set; }
}
