using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed class BankAccountEditInput
{
    public Guid? Id { get; set; }
    public Guid RowStamp { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public Guid? BankId { get; set; }
    public string AccountNumber { get; set; } = "";
    public string? Iban { get; set; }
    public string? CardNumber { get; set; }
    public string? Title { get; set; }
    public string? BranchName { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// حساب‌های بانکی اختصاصی هر شرکت. حساب‌ها مستقل از سال مالی‌اند؛
/// این سرویس نه مانده‌ای می‌سازد و نه سند حسابداری خودکار صادر می‌کند.
/// </summary>
public sealed class FinanceBankAccountService(IWotalDb db, NumericCodeService codes)
{
    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    public Task<List<FinanceBank>> BanksAsync() =>
        db.Query<FinanceBank>().AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).ToListAsync();

    public Task<List<FinanceBankAccount>> ListAsync(Guid companyId) =>
        db.Query<FinanceBankAccount>().AsNoTracking().Include(x => x.Bank)
            .Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).ToListAsync();

    public Task<FinanceBankAccount?> FindAsync(Guid companyId, Guid id) =>
        db.Query<FinanceBankAccount>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id);

    public static BankAccountEditInput ToInput(FinanceBankAccount x) => new()
    {
        Id = x.Id, RowStamp = x.RowStamp, CompanyId = x.CompanyId, Code = x.Code,
        BankId = x.BankId, AccountNumber = x.AccountNumber, Iban = x.Iban,
        CardNumber = x.CardNumber, Title = x.Title, BranchName = x.BranchName,
        IsActive = x.IsActive
    };

    public async Task<(Guid? Id, string? Error)> SaveAsync(BankAccountEditInput input)
    {
        if (input.CompanyId == Guid.Empty ||
            !await db.Query<Company>().AsNoTracking().AnyAsync(x => x.Id == input.CompanyId))
            return (null, "شرکت معتبر انتخاب نشده است.");
        if (input.BankId is not Guid bankId || bankId == Guid.Empty ||
            !await db.Query<FinanceBank>().AsNoTracking().AnyAsync(x => x.Id == bankId && x.IsActive))
            return (null, "یک بانک فعال از فهرست انتخاب کنید.");

        // شناسه‌های بانکی رشته‌اند و صفر ابتدای آن‌ها حفظ می‌شود.
        var accountNumber = Persian.ToEnglish(input.AccountNumber ?? "").Trim();
        var iban = NormalizeIban(input.Iban);
        var card = CleanDigits(input.CardNumber);
        var title = Optional(input.Title);
        var branch = Optional(input.BranchName);
        if (!DigitsOnly(accountNumber) || accountNumber.Length > 40)
            return (null, "شماره حساب الزامی است و باید فقط عدد (حداکثر ۴۰ رقم) باشد.");
        if (iban is not null && !ValidIranIban(iban))
            return (null, "شماره شبا باید IR به همراه ۲۴ رقم معتبر باشد.");
        if (card is not null && (card.Length != 16 || !DigitsOnly(card)))
            return (null, "شماره کارت در صورت ورود باید ۱۶ رقم باشد.");
        if ((title?.Length ?? 0) > 120 || (branch?.Length ?? 0) > 150)
            return (null, "عنوان حساب یا نام شعبه بیشتر از حد مجاز است.");

        if (await db.Query<FinanceBankAccount>().IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(x => x.Id != input.Id && x.CompanyId == input.CompanyId &&
                           x.BankId == bankId && x.AccountNumber == accountNumber))
            return (null, "این شماره حساب برای بانک انتخاب‌شده در شرکت قبلاً ثبت شده است.");

        var isNew = input.Id is null;
        var autoCode = string.IsNullOrWhiteSpace(input.Code);
        for (int attempt = 0; attempt < (isNew && autoCode ? 3 : 1); attempt++)
        {
            var resolved = await codes.ResolveAsync<FinanceBankAccount>(
                autoCode ? null : input.Code, input.Id,
                x => x.CompanyId == input.CompanyId);
            if (!resolved.IsValid) return (null, resolved.Error);
            try
            {
                FinanceBankAccount entity;
                if (isNew)
                {
                    entity = new FinanceBankAccount { CompanyId = input.CompanyId };
                    db.Add(entity);
                }
                else
                {
                    entity = await db.Query<FinanceBankAccount>()
                        .FirstOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == input.CompanyId)
                        ?? throw new InvalidOperationException("حساب بانکی پیدا نشد.");
                    if (entity.RowStamp != input.RowStamp)
                        return (null, "این حساب توسط کاربر دیگری تغییر کرده است؛ مجدداً باز کنید.");
                }
                if (!isNew && await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.BankAccountId == entity.Id) &&
                    (entity.BankId != bankId || entity.AccountNumber != accountNumber))
                    return (null, "این حساب در سند چک استفاده شده است؛ بانک و شماره حساب قابل تغییر نیستند.");
                entity.Code = resolved.Value!;
                entity.BankId = bankId;
                entity.AccountNumber = accountNumber;
                entity.Iban = iban;
                entity.CardNumber = card;
                entity.Title = title;
                entity.BranchName = branch;
                entity.IsActive = input.IsActive;
                await db.SaveChangesAsync();
                return (entity.Id, null);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return (null, "اطلاعات حساب هم‌زمان تغییر کرده است؛ دوباره تلاش کنید.");
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (isNew && autoCode && attempt < 2) continue;
                return (null, "ذخیره انجام نشد؛ کد یا شماره حساب تکراری است.");
            }
            catch (InvalidOperationException ex)
            {
                db.ResetTracking();
                return (null, ex.Message);
            }
        }
        return (null, "تخصیص کد داخلی انجام نشد؛ دوباره تلاش کنید.");
    }

    public async Task<string?> DeleteAsync(Guid companyId, Guid id)
    {
        var account = await db.Query<FinanceBankAccount>()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (account is null) return "حساب بانکی پیدا نشد.";
        if (await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.BankAccountId == id))
            return "این حساب بانکی در سند چک استفاده شده است و قابل حذف نیست؛ می‌توانید غیرفعالش کنید.";
        // حذف نرم؛ کد داخلی و شماره حسابِ قبلی دوباره تخصیص داده نمی‌شود.
        db.Remove(account);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException) { db.ResetTracking(); return "اطلاعات حساب تغییر کرده است."; }
        catch (DbUpdateException) { db.ResetTracking(); return "حذف حساب بانکی انجام نشد."; }
    }

    private static string? Optional(string? raw) =>
        string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();

    private static string? CleanDigits(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return Persian.ToEnglish(raw).Replace(" ", "").Replace("-", "").Trim();
    }

    private static string? NormalizeIban(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var normalized = Persian.ToEnglish(raw).Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
        return normalized.Length == 24 && DigitsOnly(normalized) ? "IR" + normalized : normalized;
    }

    private static bool DigitsOnly(string value) =>
        value.Length > 0 && value.All(x => x is >= '0' and <= '9');

    private static bool ValidIranIban(string value)
    {
        if (value.Length != 26 || !value.StartsWith("IR", StringComparison.Ordinal) ||
            !DigitsOnly(value[2..])) return false;
        // ISO 13616: انتقال چهار کاراکتر اول به انتها و محاسبه باقیمانده بر ۹۷.
        var rearranged = value[4..] + value[..4];
        var remainder = 0;
        foreach (var c in rearranged)
        {
            if (c is >= '0' and <= '9') remainder = (remainder * 10 + c - '0') % 97;
            else if (c is >= 'A' and <= 'Z')
            {
                var letter = c - 'A' + 10;
                remainder = (remainder * 100 + letter) % 97;
            }
            else return false;
        }
        return remainder == 1;
    }
}
