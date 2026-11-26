using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>ماهیت چک: دریافتی از شخص یا پرداختی به شخص.</summary>
public enum ChequeDirection { Received = 1, Issued = 2 }

/// <summary>وضعیت پیگیری؛ در این فاز هیچ سند حسابداری خودکاری ایجاد نمی‌کند.</summary>
public enum ChequeStatus
{
    Received = 1,
    Deposited = 2,
    Collected = 3,
    ReceivedBounced = 4,
    Returned = 5,
    Issued = 6,
    Cleared = 7,
    IssuedBounced = 8,
    Cancelled = 9
}

/// <summary>
/// دفتر چک شرکت؛ مبلغ همیشه به تومان ذخیره می‌شود. تاریخ‌ها میلادی در دیتابیس
/// و در رابط کاربری با تقویم شمسی نمایش داده می‌شوند.
/// </summary>
public sealed class FinanceCheque : Entity, ICompanyScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = ""; // کد پیگیری داخلی، مستقل از شماره بانکی چک
    public ChequeDirection Direction { get; set; }
    public Guid PersonId { get; set; }
    public Person Person { get; set; } = null!;
    public string ChequeNumber { get; set; } = "";
    public string? SayadiId { get; set; }
    // چک‌های قبلی ممکن است هنوز BankId نداشته باشند؛ نام بانک برای سوابق قبلی حفظ می‌شود.
    public Guid? BankId { get; set; }
    public FinanceBank? Bank { get; set; }
    public string BankName { get; set; } = "";
    public string? BranchName { get; set; }
    public string? AccountReference { get; set; } // شرح حساب/شناسه بانکی؛ نه جدول حساب بانکی
    public decimal AmountToman { get; set; }
    public DateTime DocumentDate { get; set; } // تاریخ دریافت/صدور
    public DateTime DueDate { get; set; }
    public DateTime? SettlementDate { get; set; }
    public ChequeStatus Status { get; set; }
    public string? Description { get; set; }
}

public static class ChequeLabels
{
    public static string Direction(ChequeDirection value) => value == ChequeDirection.Received
        ? "دریافتی" : "پرداختی";

    public static string Status(ChequeStatus value) => value switch
    {
        ChequeStatus.Received => "دریافت‌شده",
        ChequeStatus.Deposited => "واگذارشده به بانک",
        ChequeStatus.Collected => "وصول‌شده",
        ChequeStatus.ReceivedBounced => "برگشتی (دریافتی)",
        ChequeStatus.Returned => "مستردشده",
        ChequeStatus.Issued => "صادرشده",
        ChequeStatus.Cleared => "پاس‌شده",
        ChequeStatus.IssuedBounced => "برگشتی (پرداختی)",
        ChequeStatus.Cancelled => "باطل‌شده",
        _ => "نامشخص"
    };

    public static readonly ChequeStatus[] ReceivedStatuses =
    [ChequeStatus.Received, ChequeStatus.Deposited, ChequeStatus.Collected,
     ChequeStatus.ReceivedBounced, ChequeStatus.Returned];

    public static readonly ChequeStatus[] IssuedStatuses =
    [ChequeStatus.Issued, ChequeStatus.Cleared, ChequeStatus.IssuedBounced, ChequeStatus.Cancelled];

    public static IReadOnlyList<ChequeStatus> AllowedStatuses(ChequeDirection direction) =>
        direction == ChequeDirection.Received ? ReceivedStatuses : IssuedStatuses;

    public static ChequeStatus DefaultStatus(ChequeDirection direction) =>
        direction == ChequeDirection.Received ? ChequeStatus.Received : ChequeStatus.Issued;

    public static bool IsOutstanding(ChequeStatus status) =>
        status is ChequeStatus.Received or ChequeStatus.Deposited or ChequeStatus.Issued;
}
