using System.Text.Json;
using System.Text.Json.Serialization;
using Wotal.Finance.Domain;

namespace Wotal.Finance.Services;

public sealed record AccountChartRow(
    string Code, string? ParentCode, string Name, AccountNature Nature,
    bool IsActive = true, string? Description = null, AccountUsageRole[]? Usages = null);

public sealed record ChartChequeDefault(
    ChequeDirection Direction, ChequeVoucherEvent Event, string DebitCode, string CreditCode);

public sealed record AccountChartFile(int Version, AccountChartRow[] Accounts, ChartChequeDefault[]? ChequeDefaults)
{
    private const int MaxRows = 2000;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static Stream OpenDefault() =>
        typeof(AccountChartFile).Assembly.GetManifestResourceStream("Wotal.Finance.BaseChart.json")
        ?? throw new InvalidOperationException("فایل الگوی پایهٔ کدینگ پیدا نشد.");

    public static async Task<IReadOnlyList<AccountChartSource>> ReadAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        using var document = JsonDocument.Parse(await reader.ReadToEndAsync());
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            var file = root.Deserialize<AccountChartFile>(Options);
            if (file?.Version != 1 || file.Accounts is not { Length: > 0 and <= MaxRows })
                throw new FormatException($"نسخه یا تعداد حساب‌های فایل معتبر نیست. حداکثر {MaxRows} حساب مجاز است.");
            return [new AccountChartSource("کدینگ فایل", file)];
        }

        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() is 0 or > MaxRows)
            throw new FormatException("فایل باید الگوی کدینگ یا آرایهٔ خروجی جدول حساب‌ها باشد.");

        var legacy = root.Deserialize<LegacyRow[]>(Options)!;
        if (legacy.Any(x => x is null || x.CompanyId == Guid.Empty || x.Id == Guid.Empty))
            throw new FormatException("شناسهٔ حساب یا شرکت در فایل خروجی جدول معتبر نیست.");

        return legacy.Where(x => !x.IsDeleted).GroupBy(x => x.CompanyId).OrderByDescending(g => g.Count())
            .Select(g => ConvertLegacy(g.ToArray())).ToArray();
    }

    private static AccountChartSource ConvertLegacy(LegacyRow[] accounts)
    {
        var rootName = accounts.FirstOrDefault(x => x.ParentId is null && x.Code == "1")?.Name ?? "شرکت مبدأ";
        var label = $"{rootName} · {accounts.Length} حساب";
        if (accounts.Select(x => x.Id).Distinct().Count() != accounts.Length)
            return new AccountChartSource(label, null, "شناسهٔ حساب تکراری است.");
        var codeById = accounts.ToDictionary(x => x.Id, x => x.Code);
        if (accounts.Any(x => x.ParentId is Guid id && !codeById.ContainsKey(id)))
            return new AccountChartSource(label, null, "حساب مادر در ردیف‌های فعال همین شرکت وجود ندارد.");

        var rows = accounts.Select(x => new AccountChartRow(x.Code,
            x.ParentId is Guid id ? codeById[id] : null, x.Name, x.Nature, x.IsActive, x.Description)).ToArray();
        return new AccountChartSource(label, new AccountChartFile(1, rows, null));
    }

    private sealed record LegacyRow(Guid Id, Guid CompanyId, Guid? ParentId, string Code,
        string Name, AccountNature Nature, bool IsActive = true, bool IsDeleted = false, string? Description = null);
}

public sealed record AccountChartSource(string Label, AccountChartFile? Chart, string? Error = null);

public sealed record AccountChartImportResult(int Added = 0, int Enriched = 0, int Unchanged = 0,
    int ChequeDefaultsAdded = 0, string? Error = null);
