using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed partial class AccountCatalogService
{
    public async Task<AccountChartImportResult> ImportChartAsync(Guid companyId, AccountChartFile chart,
        bool apply = false, bool onlyEmpty = false)
    {
        if (companyId == Guid.Empty || !await db.Query<Company>().AnyAsync(x => x.Id == companyId))
            return new(Error: "شرکت مقصد معتبر نیست.");

        var query = db.Query<AccountingAccount>().IgnoreQueryFilters().Where(x => x.CompanyId == companyId);
        var existing = await (apply ? query : query.AsNoTracking()).ToListAsync();
        if (onlyEmpty && existing.Count > 0)
            return new(Error: "الگوی اولیه فقط برای شرکت فاقد کدینگ ایجاد می‌شود.");

        var error = ValidateChart(chart, out var rows);
        if (error is not null) return new(Error: error);

        var byCode = existing.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var occupiedCodes = existing.Select(x => NumericKey(x.Code)).ToHashSet(StringComparer.Ordinal);
        var additions = new List<AccountingAccount>();
        var enrichments = new List<(AccountingAccount Account, string? Description, AccountUsageRole[] Roles)>();
        foreach (var row in rows.OrderBy(x => x.Code.Length).ThenBy(x => x.Code, StringComparer.Ordinal))
        {
            var parent = row.ParentCode is null ? null : byCode[row.ParentCode];
            if (byCode.TryGetValue(row.Code, out var account))
            {
                if (account.IsDeleted || account.ParentId != parent?.Id || account.Nature != row.Nature ||
                    Persian.Norm(account.Name).Trim() != Persian.Norm(row.Name).Trim())
                    return new(Error: $"کد {row.Code} با حساب موجود یا حذف‌شدهٔ مقصد تعارض دارد.");

                var description = string.IsNullOrWhiteSpace(account.Description) ? row.Description : null;
                var addRoles = (row.Usages ?? []).Except(account.Usages.Select(x => x.Role)).ToArray();
                if (description is not null || addRoles.Length > 0)
                    enrichments.Add((account, description, addRoles));
                continue;
            }

            if (!occupiedCodes.Add(NumericKey(row.Code)))
                return new(Error: $"کد عددی {row.Code} در شرکت مقصد قبلاً استفاده شده است.");
            if (parent is { IsActive: false } && row.IsActive)
                return new(Error: $"حساب مادرِ حساب فعال {row.Code} باید فعال باشد.");

            var newAccount = new AccountingAccount
            {
                CompanyId = companyId, Code = row.Code, Name = row.Name, Description = row.Description,
                ParentId = parent?.Id, Nature = row.Nature, IsActive = row.IsActive
            };
            newAccount.Usages.AddRange((row.Usages ?? []).Select(role => new AccountingAccountUsage { Role = role }));
            byCode.Add(row.Code, newAccount);
            additions.Add(newAccount);
        }

        var newDefaults = new List<FinanceChequeAccountDefault>();
        if (chart.ChequeDefaults is { Length: > 0 })
        {
            var current = await db.Query<FinanceChequeAccountDefault>().AsNoTracking()
                .Where(x => x.CompanyId == companyId).ToListAsync();
            var configured = current.Select(x => (x.Direction, x.Event)).ToHashSet();
            var seen = new HashSet<(ChequeDirection, ChequeVoucherEvent)>();
            var allAccounts = byCode.Values.ToArray();
            foreach (var setting in chart.ChequeDefaults)
            {
                if (setting is null || !Enum.IsDefined(setting.Direction) || !Enum.IsDefined(setting.Event) ||
                    !seen.Add((setting.Direction, setting.Event)) ||
                    !byCode.TryGetValue(NormalizeCode(setting.DebitCode), out var debit) ||
                    !byCode.TryGetValue(NormalizeCode(setting.CreditCode), out var credit) ||
                    debit.Id == credit.Id || !IsActivePostingAccount(debit, allAccounts) ||
                    !IsActivePostingAccount(credit, allAccounts))
                    return new(Error: "یکی از الگوهای چک تکراری است یا به دو حساب معینِ فعال ارجاع نمی‌دهد.");

                if (!configured.Contains((setting.Direction, setting.Event)))
                {
                    newDefaults.Add(new FinanceChequeAccountDefault
                    {
                        CompanyId = companyId, Direction = setting.Direction, Event = setting.Event,
                        DebitAccountId = debit.Id, CreditAccountId = credit.Id
                    });
                }
            }
        }

        var result = new AccountChartImportResult(additions.Count, enrichments.Count,
            rows.Count - additions.Count - enrichments.Count, newDefaults.Count);
        if (!apply || additions.Count + enrichments.Count + newDefaults.Count == 0) return result;

        try
        {
            foreach (var account in additions) db.Add(account);
            foreach (var (account, description, roles) in enrichments)
            {
                if (description is not null) account.Description = description;
                account.Usages.AddRange(roles.Select(role => new AccountingAccountUsage { Role = role }));
                account.RowStamp = Guid.NewGuid();
            }
            foreach (var setting in newDefaults) db.Add(setting);
            await db.SaveChangesAsync();
            return result;
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return new(Error: "ورود کدینگ ذخیره نشد. اگر اطلاعات هم‌زمان تغییر کرده، دوباره پیش‌نمایش بگیرید.");
        }
    }

    private static string? ValidateChart(AccountChartFile chart, out List<AccountChartRow> rows)
    {
        rows = [];
        if (chart.Version != 1 || chart.Accounts is not { Length: > 0 and <= 2000 })
            return "نسخه یا تعداد حساب‌های فایل معتبر نیست.";

        var byCode = new Dictionary<string, AccountChartRow>(StringComparer.Ordinal);
        var numericCodes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in chart.Accounts)
        {
            if (row is null) return "یکی از ردیف‌های حساب خالی است.";
            var code = NormalizeCode(row.Code);
            var parent = NormalizeCode(row.ParentCode);
            var name = row.Name?.Trim() ?? "";
            var description = row.Description?.Trim();
            if (code.Length is 0 or > MaxCodeLength || !code.All(char.IsAsciiDigit) ||
                name.Length is 0 or > 200 || description?.Length > 300 || !Enum.IsDefined(row.Nature) ||
                row.Usages?.Any(role => !Enum.IsDefined(role)) == true)
                return $"اطلاعات حساب «{code}» معتبر نیست. کد، عنوان، ماهیت و کاربردها را بررسی کنید.";

            var normalized = row with
            {
                Code = code, ParentCode = parent.Length == 0 ? null : parent,
                Name = name, Description = string.IsNullOrEmpty(description) ? null : description
            };
            if (!numericCodes.Add(NumericKey(code)))
                return $"کد عددی {code} در فایل تکراری است.";
            byCode.Add(code, normalized);
            rows.Add(normalized);
        }

        foreach (var row in rows)
        {
            int level = 1;
            var child = row;
            while (child.ParentCode is { } parentCode)
            {
                if (++level > 3 || !byCode.TryGetValue(parentCode, out var parent) ||
                    child.Code.Length <= parent.Code.Length ||
                    !child.Code.StartsWith(parent.Code, StringComparison.Ordinal) ||
                    NumericKey(child.Code[parent.Code.Length..]).Length == 0 ||
                    (child.IsActive && !parent.IsActive))
                    return $"رابطهٔ حساب {row.Code} با حساب مادر معتبر نیست. والدها باید در فایل باشند و ساختار گروه، کل و معین رعایت شود.";
                child = parent;
            }
        }
        return null;
    }

    private static bool IsActivePostingAccount(AccountingAccount account, AccountingAccount[] accounts) =>
        !account.IsDeleted && account.IsActive && GetLevel(account, accounts) == 3;

    private static string NormalizeCode(string? value) => Persian.ToEnglish(value ?? "").Trim();

    private static string NumericKey(string value) => value.TrimStart('0');
}
