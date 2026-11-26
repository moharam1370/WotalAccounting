using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

/// <summary>
/// مدیریت یکپارچه کدینگ یک شرکت؛ سطح حساب از زنجیره ParentId محاسبه می‌شود.
/// کدگذاری سلسله‌مراتبی تنها برای حساب‌ها است و NumericCodeService دیگر ماژول‌ها تغییر نمی‌کند.
/// </summary>
public sealed partial class AccountCatalogService(IWotalDb db)
{
    private const int MaxCodeLength = 20;
    internal const string TradeReceivablesCode = "121";
    internal const string ServiceRevenueCode = "412";

    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<List<AccountingAccount>> ListAsync(Guid companyId)
    {
        if (companyId == Guid.Empty) return new();
        var accounts = await db.Query<AccountingAccount>().AsNoTracking()
            .Where(x => x.CompanyId == companyId).Include(x => x.Parent).ToListAsync();
        return accounts.OrderBy(x => x.Code.Length).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
    }

    public static int GetLevel(AccountingAccount account, IReadOnlyCollection<AccountingAccount> accounts)
    {
        int level = 1;
        var byId = accounts.ToDictionary(x => x.Id);
        var seen = new HashSet<Guid> { account.Id };
        Guid? parent = account.ParentId;
        while (parent is Guid id)
        {
            if (!seen.Add(id) || !byId.TryGetValue(id, out var entity)) return 4;
            level++;
            parent = entity.ParentId;
            if (level > 3) return level;
        }
        return level;
    }

    public static string LevelTitle(int level) => level switch
    {
        1 => "گروه", 2 => "کل", 3 => "معین", _ => "ساختار نامعتبر"
    };

    public async Task<string?> SaveAsync(AccountingAccount input, bool isNew, IEnumerable<AccountUsageRole>? roles = null)
    {
        var description = input.Description?.Trim();
        if (description?.Length > 300) return "توضیح حساب حداکثر ۳۰۰ کاراکتر دارد.";
        var requestedRoles = roles?.ToHashSet();
        if (requestedRoles?.Any(role => !Enum.IsDefined(role)) == true)
            return "کاربرد حساب معتبر نیست.";

        var title = (input.Name ?? string.Empty).Trim();
        if (title.Length is 0 or > 200) return "عنوان حساب الزامی است و حداکثر ۲۰۰ کاراکتر دارد.";
        if (input.CompanyId == Guid.Empty ||
            !await db.Query<Company>().AnyAsync(x => x.Id == input.CompanyId))
            return "شرکت انتخاب‌شده معتبر نیست.";
        if (!Enum.IsDefined(input.Nature)) return "ماهیت حساب معتبر نیست.";

        var accounts = await db.Query<AccountingAccount>().AsNoTracking()
            .Where(x => x.CompanyId == input.CompanyId).ToListAsync();
        var original = isNew ? null : accounts.FirstOrDefault(x => x.Id == input.Id);
        if (!isNew && original is null) return "حساب موردنظر پیدا نشد.";
        if (original is not null && original.RowStamp != input.RowStamp)
            return "حساب توسط کاربر دیگری تغییر کرده است؛ فهرست را تازه‌سازی کنید.";

        AccountingAccount? parent = null;
        if (input.ParentId is Guid parentId)
        {
            if (parentId == input.Id) return "حساب نمی‌تواند مادر خودش باشد.";
            parent = accounts.FirstOrDefault(x => x.Id == parentId);
            if (parent is null) return "حساب مادر در شرکت انتخاب‌شده وجود ندارد.";
            if (GetLevel(parent, accounts) >= 3)
                return "حساب معین نمی‌تواند دارای زیرمجموعه باشد؛ حساب مادر باید گروه یا کل باشد.";
            if (!parent.IsActive) return "حساب مادر باید فعال باشد.";
        }

        int level = parent is null ? 1 : GetLevel(parent, accounts) + 1;
        if (level > 3) return "کدینگ فقط سه سطح گروه، کل و معین دارد.";

        bool hasChildren = accounts.Any(x => x.ParentId == input.Id);
        if (hasChildren && original is not null && original.ParentId != input.ParentId)
            return "حساب دارای زیرمجموعه را نمی‌توان به حساب مادر دیگری منتقل کرد.";
        if (hasChildren && level == 3)
            return "حساب معین نمی‌تواند زیرمجموعه داشته باشد.";
        if (!input.IsActive && hasChildren && accounts.Any(x => x.ParentId == input.Id && x.IsActive))
            return "ابتدا حساب‌های فرزند فعال را غیرفعال کنید.";

        string requested = Persian.ToEnglish(input.Code ?? string.Empty).Trim();
        bool automatic = requested.Length == 0;
        if (!automatic && (requested.Length > MaxCodeLength || !requested.All(char.IsAsciiDigit)))
            return "کد حساب باید فقط عددی و حداکثر ۲۰ رقم باشد.";

        int tries = isNew && automatic ? 3 : 1;
        for (int attempt = 0; attempt < tries; attempt++)
        {
            var rawCodes = await db.Query<AccountingAccount>().IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == input.CompanyId)
                .Select(x => new { x.Id, x.ParentId, x.Code }).ToListAsync();
            var allCodes = rawCodes.Select(x => (x.Id, x.ParentId, x.Code)).ToList();
            string code = automatic ? GenerateCode(parent, allCodes) : requested;
            if (code.Length > MaxCodeLength) return "ظرفیت کدهای این سطح تکمیل شده است.";
            if (CodeUsed(code, allCodes.Where(x => isNew || x.Id != input.Id).Select(x => x.Code)))
                return "کد حساب تکراری است؛ کد دیگری وارد کنید.";

            if (parent is not null && !automatic &&
                (!code.StartsWith(parent.Code, StringComparison.Ordinal) ||
                code.Length <= parent.Code.Length ||
                !BigInteger.TryParse(code[parent.Code.Length..], CultureInfo.InvariantCulture, out var suffix) || suffix < 1))
                return $"کد حساب زیرمجموعه باید با کد حساب مادر ({parent.Code}) شروع شود و پسوند عددی مثبت داشته باشد.";

            if (hasChildren && original is not null && !string.Equals(original.Code, code, StringComparison.Ordinal))
                return "برای حفظ کدگذاری زیرمجموعه‌ها، کد حساب دارای فرزند قابل تغییر نیست.";

            if (!isNew && original is not null &&
                (original.ParentId != input.ParentId || original.Nature != input.Nature ||
                 !string.Equals(original.Code, code, StringComparison.Ordinal)) &&
                await db.Query<AccountingVoucherLine>().IgnoreQueryFilters().AnyAsync(x => x.AccountId == input.Id))
                return "حساب استفاده‌شده در سند مالی را نمی‌توان جابه‌جا کرد یا کد و ماهیت آن را تغییر داد.";

            try
            {
                AccountingAccount entity;
                if (isNew)
                {
                    entity = input;
                    db.Add(entity);
                }
                else
                {
                    entity = await db.Query<AccountingAccount>()
                        .FirstOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == input.CompanyId)
                        ?? throw new InvalidOperationException("حساب موردنظر پیدا نشد.");
                }
                entity.Code = code;
                entity.Name = title;
                entity.Description = string.IsNullOrEmpty(description) ? null : description;
                if (requestedRoles is not null && !requestedRoles.SetEquals(entity.Usages.Select(x => x.Role)))
                {
                    entity.Usages.RemoveAll(x => !requestedRoles.Contains(x.Role));
                    foreach (var role in requestedRoles.Except(entity.Usages.Select(x => x.Role)))
                        entity.Usages.Add(new AccountingAccountUsage { Role = role });

                    // تغییر کاربرد نیز باید از کنترل هم‌زمانی حساب عبور کند.
                    if (!isNew) entity.RowStamp = Guid.NewGuid();
                }
                entity.ParentId = input.ParentId;
                entity.Nature = input.Nature;
                entity.IsActive = input.IsActive;
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return "حساب توسط کاربر دیگری تغییر کرده است؛ فهرست را تازه‌سازی کنید.";
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (automatic && isNew && attempt + 1 < tries) continue;
                return "ذخیره انجام نشد؛ کد تکراری است یا رابطه حساب‌ها معتبر نیست.";
            }
            catch (InvalidOperationException ex)
            {
                db.ResetTracking();
                return ex.Message;
            }
        }
        return "تخصیص کد خودکار انجام نشد؛ دوباره تلاش کنید.";
    }

    private static bool CodeUsed(string candidate, IEnumerable<string> values)
    {
        if (!BigInteger.TryParse(candidate, CultureInfo.InvariantCulture, out var number)) return true;
        return values.Any(x => BigInteger.TryParse(x, CultureInfo.InvariantCulture, out var n) && n == number);
    }

    // فرزند اول 11 برای والد 1، فرزند اول 111 برای والد 11 و ...
    // ارتباط واقعی از ParentId است؛ هیچ وابستگی به تعداد ارقام سطح وجود ندارد.
    private static string GenerateCode(AccountingAccount? parent,
        IEnumerable<(Guid Id, Guid? ParentId, string Code)> all)
    {
        string prefix = parent?.Code ?? string.Empty;
        var siblings = all.Where(x => x.ParentId == parent?.Id).ToList();
        BigInteger max = BigInteger.Zero;
        foreach (var sibling in siblings)
        {
            if (!sibling.Code.StartsWith(prefix, StringComparison.Ordinal)) continue;
            string suffix = sibling.Code[prefix.Length..];
            if (BigInteger.TryParse(suffix, CultureInfo.InvariantCulture, out var value) && value > max)
                max = value;
        }
        var occupied = all.Select(x => x.Code).ToArray();
        string candidate;
        do
        {
            max++;
            candidate = prefix + max.ToString(CultureInfo.InvariantCulture);
        } while (candidate.Length <= MaxCodeLength && CodeUsed(candidate, occupied));
        return candidate;
    }

    /// <summary>
    /// ایجاد خودکار کدینگ پایه فقط در صورت فقدان کامل سابقه کدینگ یک شرکت.
    /// رکوردهای حذف نرم نیز بررسی می‌شوند تا پاک‌کردن عمدی حساب‌ها باعث بازسازی ناخواسته نشود.
    /// </summary>
    public async Task<string?> EnsureInitialChartAsync(Guid companyId)
    {
        if (companyId == Guid.Empty)
            return "شرکت معتبر نیست.";

        if (await db.Query<AccountingAccount>().IgnoreQueryFilters()
                .AnyAsync(x => x.CompanyId == companyId))
            return null;

        var error = await CreateInitialChartAsync(companyId);
        if (error is null) return null;

        // اگر نمونه دیگری از برنامه هم‌زمان الگو را ایجاد کرده، این وضعیت خطا نیست.
        if (await db.Query<AccountingAccount>().IgnoreQueryFilters()
                .AnyAsync(x => x.CompanyId == companyId))
            return null;

        return error;
    }

    public async Task<string?> CreateInitialChartAsync(Guid companyId)
    {
        await using var stream = AccountChartFile.OpenDefault();
        var file = await AccountChartFile.ReadAsync(stream);
        var chart = file.Single().Chart!;
        var result = await ImportChartAsync(companyId, chart, apply: true, onlyEmpty: true);
        return result.Error;
    }

    public async Task<string?> DeleteAsync(Guid companyId, Guid accountId)
    {
        if (await db.Query<AccountingVoucherLine>().IgnoreQueryFilters()
                .AnyAsync(x => x.AccountId == accountId))
            return "این حساب در اسناد حسابداری استفاده شده و قابل حذف نیست؛ می‌توانید آن را غیرفعال کنید.";
        if (await db.Query<AccountingAccount>()
                .AnyAsync(x => x.CompanyId == companyId && x.ParentId == accountId))
            return "این حساب زیرمجموعه دارد؛ ابتدا حساب‌های فرزند را بررسی کنید.";
        var entity = await db.Query<AccountingAccount>()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == accountId);
        if (entity is null) return "حساب موردنظر پیدا نشد.";
        try
        {
            db.Remove(entity);
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "این حساب در بخش دیگری استفاده شده و امکان حذف ندارد.";
        }
    }
}
