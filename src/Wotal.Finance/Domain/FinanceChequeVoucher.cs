using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>هر چک می‌تواند یک سند ثبت اولیه و یک سند وصول/پاس داشته باشد.</summary>
public enum ChequeVoucherEvent { Registration = 1, Settlement = 2, Reversal = 3 }

/// <summary>
/// ارتباط رویداد چک با سند مالی؛ چک مستقل از سال مالی است و سال مالی را سند تعیین می‌کند.
/// Snapshot مبلغ/تاریخ از بازنویسی سابقه رویداد جلوگیری می‌کند.
/// </summary>
public sealed class FinanceChequeVoucher : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public Guid ChequeId { get; set; }
    public FinanceCheque Cheque { get; set; } = null!;
    public ChequeVoucherEvent Event { get; set; }
    public DateTime EventDate { get; set; }
    public decimal AmountToman { get; set; }
    public Guid VoucherId { get; set; }
    public AccountingVoucher Voucher { get; set; } = null!;
    /// <summary>فقط رویداد وصول/پاس؛ نام و مشخصات حساب از جدول حساب‌های شرکت خوانده می‌شوند.</summary>
    public Guid? BankAccountId { get; set; }
    public FinanceBankAccount? BankAccount { get; set; }
}
