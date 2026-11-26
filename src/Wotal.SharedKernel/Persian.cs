using System.Globalization;
using System.Text.RegularExpressions;
namespace Wotal.SharedKernel;
public static class Persian
{
    public static readonly PersianCalendar Pc = new();
    public static readonly string[] Months = { "فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند" };
    public static readonly string[] WeekDays = { "ش","ی","د","س","چ","پ","ج" };
    static readonly string[] Days = { "یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه" };
    public static string Digits(string s) { var c = s.ToCharArray(); for (int i = 0; i < c.Length; i++) if (c[i] >= '0' && c[i] <= '9') c[i] = (char)('۰' + (c[i] - '0')); return new string(c); }
    public static string Date(DateTime d) => Digits($"{Pc.GetYear(d):0000}/{Pc.GetMonth(d):00}/{Pc.GetDayOfMonth(d):00}");
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Iran Standard Time" : "Asia/Tehran");

    public static string Timestamp(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran);
        return Digits(local.ToString("HH:mm", CultureInfo.InvariantCulture)) + "  -  " + Date(local);
    }

    public static string DocumentStamp(DateTime date, DateTime utc)
    {
        if (utc == default) return Date(date);
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran);
        return local.Date == date.Date ? Timestamp(utc) : Date(date) + " (ثبت: " + Timestamp(utc) + ")";
    }

    public static string LongDate(DateTime d) => Digits($"{Days[(int)d.DayOfWeek]}، {Pc.GetDayOfMonth(d)} {Months[Pc.GetMonth(d) - 1]} {Pc.GetYear(d)}");
    public static string Money(decimal v) => MoneyAmount.FormatWithUnit(v, MoneyUnit.Toman);
    public static string ToEnglish(string s) { var c = s.ToCharArray(); for (int i = 0; i < c.Length; i++) { if (c[i] >= '۰' && c[i] <= '۹') c[i] = (char)('0' + c[i] - '۰'); else if (c[i] >= '٠' && c[i] <= '٩') c[i] = (char)('0' + c[i] - '٠'); } return new string(c); }
    public static string Norm(string? s) => ToEnglish(s ?? "").Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", "").Replace('،', ' ').ToLowerInvariant();
    public static bool TryParse(string? s, out DateTime d)
    {
        d = default; if (string.IsNullOrWhiteSpace(s)) return false;
        var m = Regex.Match(ToEnglish(s.Trim()), @"^(\d{4})[/\-.]?(\d{1,2})[/\-.]?(\d{1,2})$");
        if (!m.Success) return false;
        int y = int.Parse(m.Groups[1].Value), mo = int.Parse(m.Groups[2].Value), da = int.Parse(m.Groups[3].Value);
        if (y < 1 || y > 9377 || mo < 1 || mo > 12 || da < 1 || da > Pc.GetDaysInMonth(y, mo)) return false;
        d = Pc.ToDateTime(y, mo, da, 0, 0, 0, 0); return true;
    }
    public static string Num(int v) => Digits(v.ToString());
}
