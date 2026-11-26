using System.Globalization;

namespace Wotal.SharedKernel;

/// <summary>واحد صرفاً نمایشیِ مبالغ؛ تمام مبالغ برنامه بر حسب تومان ذخیره می‌شوند.</summary>
public enum MoneyUnit
{
    Toman = 0,
    Rial = 1
}

/// <summary>تنها مرجع تبدیل و نمایش مبالغ پولی در Wotal.</summary>
public static class MoneyAmount
{
    public const decimal RialsPerToman = 10m;

    public static decimal ConvertForDisplay(decimal amountInToman, MoneyUnit unit) => unit switch
    {
        MoneyUnit.Toman => amountInToman,
        MoneyUnit.Rial => checked(amountInToman * RialsPerToman),
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static string UnitName(MoneyUnit unit) => unit switch
    {
        MoneyUnit.Toman => "تومان",
        MoneyUnit.Rial => "ریال",
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static bool IsWholeToman(decimal amount) => amount == decimal.Truncate(amount);

    /// <summary>
    /// ارقام صحیح بدون اعشار چاپ می‌شوند. اگر داده قدیمی دارای کسر واقعی باشد،
    /// برای جلوگیری از مخفی‌شدن مبلغ واقعی، کسر غیرصفر نمایش داده می‌شود.
    /// </summary>
    public static string FormatNumber(decimal amountInToman, MoneyUnit unit = MoneyUnit.Toman)
    {
        var converted = ConvertForDisplay(amountInToman, unit);
        var format = converted == decimal.Truncate(converted) ? "N0" : "#,##0.##";
        return Persian.Digits(converted.ToString(format, CultureInfo.InvariantCulture));
    }

    public static string FormatWithUnit(decimal amountInToman, MoneyUnit unit = MoneyUnit.Toman) =>
        $"{FormatNumber(amountInToman, unit)} {UnitName(unit)}";
}
