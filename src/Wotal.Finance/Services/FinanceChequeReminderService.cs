using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed record ChequeReminderSettingsInput(
    bool IsEnabled = true,
    string DaysBefore = "7,3,1",
    bool NotifyOnDueDate = true,
    bool NotifyOverdue = true);

public enum ChequeReminderTiming { BeforeDue, DueToday, Overdue }

public sealed record ChequeReminderRow(
    Guid ChequeId, Guid CompanyId, string CompanyName, string Code,
    string ChequeNumber, string PersonName, string BankName,
    ChequeDirection Direction, decimal AmountToman, DateTime DueDate,
    int DaysUntilDue, ChequeReminderTiming Timing);

public sealed record ChequeReminderSummary(int Overdue, int DueToday, int BeforeDue)
{
    public int Total => Overdue + DueToday + BeforeDue;
}

/// <summary>
/// یادآوری درون‌برنامه‌ای هنگام ورود مدیر و بازکردن صفحه، بدون تایمر پس‌زمینه.
/// چک از سال مالی مستقل است و در این سرویس هیچ سندی ثبت نمی‌شود.
/// </summary>
public sealed class FinanceChequeReminderService(IWotalDb db)
{
    private static readonly ChequeReminderSettingsInput Defaults = new();

    public Task<List<Company>> CompaniesAsync() => db.Query<Company>().AsNoTracking()
        .OrderBy(x => x.Name).ToListAsync();

    public async Task<ChequeReminderSettingsInput> GetSettingsAsync(Guid companyId)
    {
        var settings = await db.Query<FinanceChequeReminderSetting>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId);
        return settings is null ? Defaults : new ChequeReminderSettingsInput(
            settings.IsEnabled, settings.DaysBefore, settings.NotifyOnDueDate, settings.NotifyOverdue);
    }

    /// <summary>فقط اعداد ۱ تا ۳۶۵؛ جداکننده و ارقام فارسی نیز مجازند.</summary>
    public static bool TryNormalizeDays(string? source, out string normalized, out string? error)
    {
        normalized = "";
        error = null;
        var value = Persian.ToEnglish(source ?? "").Replace('،', ',').Replace('؛', ',').Trim();
        if (string.IsNullOrWhiteSpace(value)) return true; // یادآوری پیش از موعد غیرفعال، سایر گزینه‌ها مستقل‌اند.
        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length > 12 || parts.Any(p => p.Length == 0 || !p.All(c => c >= '0' && c <= '9') ||
                  !int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var x) || x is < 1 or > 365))
        {
            error = "روزهای یادآوری باید عدد صحیح بین ۱ تا ۳۶۵، با ویرگول جدا شوند (مثلاً ۷،۳،۱).";
            return false;
        }
        normalized = string.Join(",", parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture))
            .Distinct().OrderByDescending(x => x));
        return true;
    }

    public async Task<string?> SaveSettingsAsync(Guid companyId, ChequeReminderSettingsInput input)
    {
        if (companyId == Guid.Empty ||
            !await db.Query<Company>().AsNoTracking().AnyAsync(x => x.Id == companyId))
            return "شرکت معتبر نیست.";
        if (!TryNormalizeDays(input.DaysBefore, out var days, out var error)) return error;
        try
        {
            var row = await db.Query<FinanceChequeReminderSetting>()
                .FirstOrDefaultAsync(x => x.CompanyId == companyId);
            if (row is null)
            {
                row = new FinanceChequeReminderSetting { CompanyId = companyId };
                db.Add(row);
            }
            row.IsEnabled = input.IsEnabled;
            row.DaysBefore = days;
            row.NotifyOnDueDate = input.NotifyOnDueDate;
            row.NotifyOverdue = input.NotifyOverdue;
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return "تنظیمات هم‌زمان تغییر کرده‌اند؛ صفحه را دوباره بارگذاری کنید.";
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "ذخیره تنظیمات انجام نشد؛ بررسی کنید برای شرکت تنظیمات تکراری ایجاد نشده باشد.";
        }
    }

    public async Task<List<ChequeReminderRow>> ListAsync(Guid companyId, DateTime today)
    {
        today = today.Date;
        var company = await db.Query<Company>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == companyId);
        if (company is null) return [];
        var rules = await GetSettingsAsync(companyId);
        if (!rules.IsEnabled) return [];
        var leadDays = ReadDays(rules.DaysBefore);
        var upperDate = today.AddDays(leadDays.Count == 0 ? 0 : leadDays.Max());
        var cheques = await db.Query<FinanceCheque>().AsNoTracking()
            .Include(x => x.Person)
            .Where(x => x.CompanyId == companyId &&
                (x.Status == ChequeStatus.Received || x.Status == ChequeStatus.Deposited ||
                 x.Status == ChequeStatus.Issued) && x.DueDate <= upperDate)
            .ToListAsync();
        return cheques.Select(x => MakeRow(x, company.Name, rules, leadDays, today))
            .OfType<ChequeReminderRow>()
            .OrderBy(x => x.DueDate).ThenBy(x => x.Code).ToList();
    }

    /// <summary>یک بررسی در شروع Circuit برای مدیر؛ صرفاً آمار چک‌ها، بدون تولید پیام برای تک‌تک چک‌ها.</summary>
    public async Task<ChequeReminderSummary> StartupSummaryAsync(DateTime today)
    {
        today = today.Date;
        var companies = await db.Query<Company>().AsNoTracking().Select(x => x.Id).ToListAsync();
        var settings = await db.Query<FinanceChequeReminderSetting>().AsNoTracking().ToListAsync();
        var options = companies.ToDictionary(id => id, id =>
        {
            var found = settings.FirstOrDefault(s => s.CompanyId == id);
            return found is null ? Defaults : new ChequeReminderSettingsInput(
                found.IsEnabled, found.DaysBefore, found.NotifyOnDueDate, found.NotifyOverdue);
        });
        if (options.Count == 0) return new ChequeReminderSummary(0, 0, 0);
        var maxDays = options.Values.Where(s => s.IsEnabled)
            .Select(s => ReadDays(s.DaysBefore).DefaultIfEmpty(0).Max()).DefaultIfEmpty(0).Max();
        var upperDate = today.AddDays(maxDays);
        var cheques = await db.Query<FinanceCheque>().AsNoTracking()
            .Where(x => (x.Status == ChequeStatus.Received || x.Status == ChequeStatus.Deposited ||
                         x.Status == ChequeStatus.Issued) && x.DueDate <= upperDate)
            .Select(x => new { x.CompanyId, x.DueDate }).ToListAsync();
        int overdue = 0, dueToday = 0, before = 0;
        foreach (var ch in cheques)
        {
            if (!options.TryGetValue(ch.CompanyId, out var rule) || !rule.IsEnabled) continue;
            var d = (ch.DueDate.Date - today).Days;
            if (d < 0 && rule.NotifyOverdue) overdue++;
            else if (d == 0 && rule.NotifyOnDueDate) dueToday++;
            else if (d > 0 && ReadDays(rule.DaysBefore).Contains(d)) before++;
        }
        return new ChequeReminderSummary(overdue, dueToday, before);
    }

    private static HashSet<int> ReadDays(string? csv) =>
        (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => int.TryParse(x, out var d) && d is >= 1 and <= 365)
            .Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToHashSet();

    private static ChequeReminderRow? MakeRow(FinanceCheque x, string companyName,
        ChequeReminderSettingsInput settings, HashSet<int> days, DateTime today)
    {
        var remaining = (x.DueDate.Date - today).Days;
        ChequeReminderTiming? timing = remaining switch
        {
            < 0 when settings.NotifyOverdue => ChequeReminderTiming.Overdue,
            0 when settings.NotifyOnDueDate => ChequeReminderTiming.DueToday,
            > 0 when days.Contains(remaining) => ChequeReminderTiming.BeforeDue,
            _ => null
        };
        return timing is null ? null : new ChequeReminderRow(x.Id, x.CompanyId, companyName,
            x.Code, x.ChequeNumber, x.Person?.Name ?? "—", x.BankName,
            x.Direction, x.AmountToman, x.DueDate.Date, remaining, timing.Value);
    }
}
