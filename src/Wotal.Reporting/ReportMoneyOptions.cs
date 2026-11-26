using Wotal.SharedKernel;

namespace Wotal.Reporting;

/// <summary>
/// گزینه مشترک واحد پول برای خروجی PDF/JPG و گزارش‌های آینده؛
/// مبلغ ورودی همواره به تومان است و هیچ داده‌ای در پایگاه داده تبدیل نمی‌شود.
/// </summary>
public sealed record ReportMoneyOptions(MoneyUnit Unit = MoneyUnit.Toman)
{
    public string UnitTitle => MoneyAmount.UnitName(Unit);
    public decimal Amount(decimal storedTomanAmount) => MoneyAmount.ConvertForDisplay(storedTomanAmount, Unit);
    public string FormatNumber(decimal storedTomanAmount) => MoneyAmount.FormatNumber(storedTomanAmount, Unit);
    public string FormatWithUnit(decimal storedTomanAmount) => MoneyAmount.FormatWithUnit(storedTomanAmount, Unit);
}
