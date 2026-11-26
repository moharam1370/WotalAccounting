using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed class VoucherLineInput
{
    public Guid? AccountId { get; set; }
    public Guid? PersonId { get; set; }
    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}

public sealed class VoucherEditInput
{
    public Guid? Id { get; set; }
    public Guid RowStamp { get; set; }
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string Number { get; set; } = "";
    public DateTime DocumentDate { get; set; } = DateTime.Today;
    public string? Description { get; set; }
    public List<VoucherLineInput> Lines { get; set; } = new();
}

/// <summary>
/// عملیات مشترک اسناد برای وب و APIهای آینده؛ هیچ منطق تجاری به Razor وابسته نیست.
/// تنها پیش‌نویس ویرایش/حذف می‌شود. سند قطعی فقط خواندنی است.
/// </summary>
public sealed class AccountingVoucherService(IWotalDb db)
{
    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    public Task<List<FiscalYear>> FiscalYearsAsync(Guid companyId) =>
        db.Query<FiscalYear>().AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.StartDate).ToListAsync();

    public Task<List<AccountingAccount>> AccountsAsync(Guid companyId) =>
        db.Query<AccountingAccount>().AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code.Length).ThenBy(x => x.Code).ToListAsync();

    public Task<Dictionary<Guid, string>> VoucherAccountNamesAsync(Guid companyId, Guid[] accountIds) =>
        db.Query<AccountingAccount>().IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && accountIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Code, x.Name, x.IsActive, x.IsDeleted })
            .ToDictionaryAsync(x => x.Id, x => $"{x.Code} — {x.Name}" +
                (x.IsDeleted ? " (حذف‌شده)" : x.IsActive ? "" : " (غیرفعال)"));

    public Task<List<Person>> CompanyPersonsAsync(Guid companyId) =>
        db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Roles != PersonRoles.None)
            .Select(x => x.Person).OrderBy(x => x.Name).ToListAsync();

    public async Task<List<AccountingVoucher>> ListAsync(Guid companyId, Guid fiscalYearId)
    {
        var items = await db.Query<AccountingVoucher>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.FiscalYearId == fiscalYearId)
            .Include(x => x.Lines).ToListAsync();
        // شماره سند رشته عددی است؛ مرتب‌سازی لغوی (10 قبل از 9) صحیح نیست.
        return items.OrderByDescending(x => x.DocumentDate)
            .ThenByDescending(x => BigInteger.TryParse(x.Number, CultureInfo.InvariantCulture, out var n)
                ? n : BigInteger.Zero).ToList();
    }

    public async Task<AccountingVoucher?> FindAsync(Guid companyId, Guid fiscalYearId, Guid id) =>
        await db.Query<AccountingVoucher>().AsNoTracking()
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId && x.FiscalYearId == fiscalYearId);

    public static VoucherEditInput ToInput(AccountingVoucher source) => new()
    {
        Id = source.Id,
        RowStamp = source.RowStamp,
        CompanyId = source.CompanyId,
        FiscalYearId = source.FiscalYearId,
        Number = source.Number,
        DocumentDate = source.DocumentDate,
        Description = source.Description,
        Lines = source.Lines.OrderBy(x => x.RowNumber).Select(x => new VoucherLineInput
        {
            AccountId = x.AccountId, PersonId = x.PersonId, Description = x.Description,
            Debit = x.Debit, Credit = x.Credit
        }).ToList()
    };

    public static bool IsBlank(VoucherLineInput line) =>
        line.AccountId is null && line.PersonId is null &&
        string.IsNullOrWhiteSpace(line.Description) && line.Debit == 0 && line.Credit == 0;

    public Task<(Guid? Id, string? Error)> SaveDraftAsync(VoucherEditInput input) =>
        SaveDraftAsync(input, null);

    internal Task<(Guid? Id, string? Error)> SaveSaleDraftAsync(VoucherEditInput input, SalesInvoice invoice) =>
        SaveDraftAsync(input, invoice);

    private async Task<(Guid? Id, string? Error)> SaveDraftAsync(VoucherEditInput input, SalesInvoice? invoice)
    {
        var year = await GetOpenFiscalYearAsync(input.CompanyId, input.FiscalYearId);
        if (year is null) return (null, "شرکت یا سال مالی معتبر و باز انتخاب نشده است.");
        if (input.DocumentDate.Date < year.StartDate.Date || input.DocumentDate.Date > year.EndDate.Date)
            return (null, "تاریخ سند باید در محدوده سال مالی انتخاب‌شده باشد.");
        if ((input.Description ?? "").Trim().Length > 1000)
            return (null, "شرح سند حداکثر ۱۰۰۰ کاراکتر است.");

        var lines = input.Lines.Where(x => !IsBlank(x)).ToList();
        var error = await ValidateLinesAsync(input.CompanyId, lines);
        if (error is not null) return (null, error);
        if (input.Id is Guid linkedVoucherId)
        {
            var source = await db.Query<FinanceChequeVoucher>().AsNoTracking()
                .FirstOrDefaultAsync(x => x.VoucherId == linkedVoucherId && x.CompanyId == input.CompanyId);
            if (source is not null && await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.ChequeId == source.ChequeId && x.Event == ChequeVoucherEvent.Reversal)) return (null,"رویداد چک سند اصلاحی دارد.");
            if (source is not null &&
                (input.DocumentDate.Date != source.EventDate.Date || lines.Count != 2 ||
                 lines.Sum(x => x.Debit) != source.AmountToman ||
                 lines.Sum(x => x.Credit) != source.AmountToman ||
                 lines.Count(x => x.Debit > 0 && x.Credit == 0) != 1 ||
                 lines.Count(x => x.Credit > 0 && x.Debit == 0) != 1))
                return (null, "در سند مرتبط با چک، تاریخ رویداد، مبلغ و ساختار دو ردیف باید حفظ شوند.");
        }

        var isNew = input.Id is null;
        var requested = Persian.ToEnglish(input.Number ?? "").Trim();
        if (!isNew && requested.Length == 0)
        {
            // هنگام ویرایش، خالی گذاشتن شماره به معنی حفظ شماره موجود است.
            var oldNumber = await db.Query<AccountingVoucher>().AsNoTracking()
                .Where(x => x.Id == input.Id && x.CompanyId == input.CompanyId && x.FiscalYearId == input.FiscalYearId)
                .Select(x => x.Number).FirstOrDefaultAsync();
            if (oldNumber is null) return (null, "سند پیدا نشد.");
            requested = oldNumber;
        }
        if (requested.Length > 0 && (!requested.All(char.IsAsciiDigit) || requested.Length > 20))
            return (null, "شماره سند باید حداکثر ۲۰ رقم و فقط عددی باشد.");
        if (requested.Length > 0 && !BigInteger.TryParse(requested, CultureInfo.InvariantCulture, out _))
            return (null, "شماره سند معتبر نیست.");
        if (requested.Length > 0)
            requested = NormalizeNumber(requested);
        if (requested == "0") return (null, "شماره سند باید بزرگ‌تر از صفر باشد.");

        for (int attempt = 0; attempt < (isNew && requested.Length == 0 ? 3 : 1); attempt++)
        {
            var existingNumbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters()
                .AsNoTracking().Where(x => x.CompanyId == input.CompanyId && x.FiscalYearId == input.FiscalYearId)
                .Select(x => new { x.Id, x.Number }).ToListAsync();
            var number = requested.Length == 0 ? NextNumber(existingNumbers.Select(x => x.Number)) : requested;
            if (number.Length > 20) return (null, "ظرفیت شماره‌گذاری سند تکمیل شده است.");
            if (existingNumbers.Any(x => x.Id != input.Id && NormalizeNumber(x.Number) == number))
                return (null, "شماره سند در این شرکت و سال مالی تکراری است.");

            if (invoice is not null)
            {
                var invoiceNumbers = await db.Query<SalesInvoice>().IgnoreQueryFilters().AsNoTracking()
                    .Where(x => x.CompanyId == input.CompanyId && x.FiscalYearId == input.FiscalYearId)
                    .Select(x => x.Number).ToListAsync();
                invoice.Number = NextNumber(invoiceNumbers);
                if (invoice.Number.Length > 20) return (null, "ظرفیت شماره‌گذاری فاکتور تکمیل شده است.");
            }

            try
            {
                AccountingVoucher voucher;
                if (isNew)
                {
                    voucher = new AccountingVoucher
                    {
                        CompanyId = input.CompanyId, FiscalYearId = input.FiscalYearId,
                        Status = VoucherStatus.Draft
                    };
                    db.Add(voucher);
                }
                else
                {
                    voucher = await db.Query<AccountingVoucher>().Include(x => x.Lines)
                        .FirstOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == input.CompanyId &&
                                                  x.FiscalYearId == input.FiscalYearId)
                        ?? throw new InvalidOperationException("سند پیدا نشد.");
                    if (voucher.Status != VoucherStatus.Draft)
                        return (null, "سند قطعی قابل ویرایش نیست.");
                    if (voucher.SourceModule is "SaleCash" or "PurchaseCash") return (null, "برای اصلاح تسویه، پیش‌نویس را حذف و تسویه صحیح را از فاکتور ثبت کنید.");
                    if (voucher.SourceModule == AccountingSourceKey.GoodsModule) return (null, "سند به برگه مبنا متصل است.");
                    if (voucher.SourceModule == AccountingSourceKey.PurchaseModule)
                        return (null, "سند خرید از فاکتور یا حواله صادر شده است.");
                    if (voucher.SourceModule == AccountingSourceKey.StockOpeningModule)
                        return (null, "مبلغ و تاریخ سند موجودی اولیه از انبار گرفته می‌شود. ردیف موجودی اولیه را ویرایش کنید.");
                    if (voucher.SourceModule == AccountingSourceKey.SalesInvoiceModule)
                        return (null, "محتوای سند فروش از فاکتور گرفته می‌شود. برای اصلاح فروش، پیش‌نویس و فاکتور را حذف و دوباره ثبت کنید.");
                    if (voucher.RowStamp != input.RowStamp)
                        return (null, "این سند در جای دیگری تغییر کرده است؛ اطلاعات را تازه‌سازی کنید.");
                    // فقط ردیف‌های پیش‌نویس جایگزین می‌شوند؛ تاریخچه سند قطعی هرگز تغییر نمی‌کند.
                    foreach (var oldLine in voucher.Lines.ToList()) db.Remove(oldLine);
                }
                voucher.Number = number;
                voucher.DocumentDate = input.DocumentDate.Date;
                voucher.Description = input.Description?.Trim();
                int row = 1;
                foreach (var line in lines)
                {
                    db.Add(new AccountingVoucherLine
                    {
                        VoucherId = voucher.Id, RowNumber = row++, AccountId = line.AccountId!.Value,
                        PersonId = line.PersonId, Description = line.Description?.Trim(),
                        Debit = line.Debit, Credit = line.Credit
                    });
                }
                if (invoice is not null)
                {
                    var source = AccountingSourceKey.ForSale(invoice.Id);
                    voucher.SourceModule = source.Module;
                    voucher.SourceEvent = source.Event;
                    voucher.SourceRecordId = source.RecordId;
                    voucher.Description = $"فروش نسیه خدمت، فاکتور شماره {invoice.Number} — {invoice.ServiceDescription}";
                    invoice.VoucherId = voucher.Id;
                    invoice.Voucher = voucher;
                    db.Add(invoice);
                }

                await db.SaveChangesAsync();
                return (voucher.Id, null);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return (null, "سند در جای دیگری تغییر کرده است؛ مجدد آن را باز کنید.");
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (invoice is not null && await db.Query<SalesInvoice>().IgnoreQueryFilters().AsNoTracking()
                    .AnyAsync(x => x.Id == invoice.Id && x.CompanyId == invoice.CompanyId))
                    return (null, "این درخواست قبلاً ثبت شده است.");
                if (isNew && requested.Length == 0 && attempt < 2) continue;
                return (null, "ذخیره سند ناموفق بود؛ شماره سند یا ارتباط اطلاعات را بررسی کنید.");
            }
            catch (InvalidOperationException ex)
            {
                db.ResetTracking();
                return (null, ex.Message);
            }
        }
        return (null, "شماره خودکار قابل تخصیص نبود؛ دوباره تلاش کنید.");
    }

    public async Task<string?> PostAsync(Guid companyId, Guid fiscalYearId, Guid id)
    {
        var year = await GetOpenFiscalYearAsync(companyId, fiscalYearId);
        if (year is null) return "سال مالی بسته یا نامعتبر است؛ قطعی‌کردن مجاز نیست.";
        var voucher = await db.Query<AccountingVoucher>().Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId && x.FiscalYearId == fiscalYearId);
        if (voucher is null) return "سند پیدا نشد.";
        if (voucher.Status != VoucherStatus.Draft) return "سند قبلاً قطعی شده است.";
        // یک سند منشأدار چک بدون ارتباط فعال و سازگار با رویداد، نباید قطعی شود.
        // این کنترل فقط برای اسناد سیستمی جدید است؛ اسناد دستی قدیمی را محدود نمی‌کند.
        if (voucher.SourceModule == "Cheque")
        {
            if (voucher.SourceRecordId is not Guid chequeId ||
                voucher.SourceEvent is not ("Registration" or "Settlement" or "Reversal"))
                return "شناسه منشأ رویداد چک ناقص است؛ قطعی‌کردن مجاز نیست.";
            var evt = voucher.SourceEvent == "Registration"
                ? ChequeVoucherEvent.Registration : voucher.SourceEvent == "Reversal" ? ChequeVoucherEvent.Reversal : ChequeVoucherEvent.Settlement;
            if (!await db.Query<FinanceChequeVoucher>().AsNoTracking().AnyAsync(link =>
                    link.CompanyId == companyId && link.VoucherId == id &&
                    link.ChequeId == chequeId && link.Event == evt))
                return "سند به رویداد معتبر و فعال چک متصل نیست؛ قبل از قطعی‌کردن ارتباط را بررسی کنید.";
        }
        if (voucher.SourceModule == AccountingSourceKey.SalesInvoiceModule &&
            !await db.Query<SalesInvoice>().AsNoTracking().AnyAsync(x =>
                x.Id == voucher.SourceRecordId && x.VoucherId == voucher.Id &&
                x.CompanyId == companyId && x.FiscalYearId == fiscalYearId))
            return "فاکتور معتبر برای این سند فروش پیدا نشد.";

        if (voucher.DocumentDate.Date < year.StartDate.Date || voucher.DocumentDate.Date > year.EndDate.Date)
            return "تاریخ سند خارج از سال مالی است.";
        var lines = voucher.Lines.OrderBy(x => x.RowNumber).Select(x => new VoucherLineInput
        {
            AccountId = x.AccountId, PersonId = x.PersonId,
            Debit = x.Debit, Credit = x.Credit, Description = x.Description
        }).ToList();
        if (lines.Count < 2) return "برای قطعی‌کردن سند حداقل دو ردیف لازم است.";
        var error = await ValidateLinesAsync(companyId, lines);
        if (error is not null) return error;
        var debit = lines.Sum(x => x.Debit);
        var credit = lines.Sum(x => x.Credit);
        if (debit <= 0 || debit != credit)
            return "سند تراز نیست؛ جمع بدهکار و بستانکار باید برابر و بیشتر از صفر باشد.";

        voucher.Status = VoucherStatus.Posted;
        voucher.PostedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException) { db.ResetTracking(); return "سند توسط کاربر دیگری تغییر کرده است."; }
        catch (DbUpdateException) { db.ResetTracking(); return "قطعی‌کردن سند انجام نشد."; }
    }

    public async Task<string?> DeleteDraftAsync(Guid companyId, Guid fiscalYearId, Guid id)
    {
        var year = await GetOpenFiscalYearAsync(companyId, fiscalYearId);
        if (year is null) return "حذف سند در سال مالی بسته مجاز نیست.";
        var voucher = await db.Query<AccountingVoucher>().Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId && x.FiscalYearId == fiscalYearId);
        if (voucher is null) return "سند پیدا نشد.";
        if (voucher.Status != VoucherStatus.Draft) return "سند قطعی قابل حذف نیست.";
        if (voucher.SourceModule == AccountingSourceKey.GoodsModule) return "سند به برگه مبنا متصل است.";
        if (voucher.SourceModule == AccountingSourceKey.PurchaseModule)
            return "سند خرید به فاکتور یا حواله متصل است.";
        if (voucher.SourceModule == AccountingSourceKey.StockOpeningModule)
            return "حذف سند موجودی اولیه از ردیف مرتبط در انبار انجام می‌شود.";
        var chequeLink = await db.Query<FinanceChequeVoucher>()
            .FirstOrDefaultAsync(x => x.VoucherId == voucher.Id && x.CompanyId == companyId);
        if (chequeLink != null && await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.ChequeId == chequeLink.ChequeId && x.Event == ChequeVoucherEvent.Reversal)) return "رویداد چک سند اصلاحی دارد.";
        if (chequeLink is not null) db.Remove(chequeLink); // حذف نرم لینک، امکان ایجاد پیش‌نویس جدید
        if (voucher.SourceModule == AccountingSourceKey.SalesInvoiceModule)
        {
            var invoice = await db.Query<SalesInvoice>().FirstOrDefaultAsync(x =>
                x.VoucherId == voucher.Id && x.CompanyId == companyId && x.FiscalYearId == fiscalYearId);
            if (invoice is not null) db.Remove(invoice);
        }
        foreach (var line in voucher.Lines.ToList()) db.Remove(line);
        db.Remove(voucher);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException) { db.ResetTracking(); return "اطلاعات سند تغییر کرده است؛ صفحه را تازه‌سازی کنید."; }
        catch (DbUpdateException) { db.ResetTracking(); return "حذف پیش‌نویس انجام نشد."; }
    }

    public Task<bool> HasPersonUsageAsync(Guid personId) =>
        db.Query<AccountingVoucherLine>().IgnoreQueryFilters().AnyAsync(x => x.PersonId == personId);

    public Task<bool> HasAccountUsageAsync(Guid accountId) =>
        db.Query<AccountingVoucherLine>().IgnoreQueryFilters().AnyAsync(x => x.AccountId == accountId);

    public Task<bool> HasFiscalYearUsageAsync(Guid fiscalYearId) =>
        db.Query<AccountingVoucher>().IgnoreQueryFilters().AnyAsync(x => x.FiscalYearId == fiscalYearId);

    private async Task<FiscalYear?> GetOpenFiscalYearAsync(Guid companyId, Guid fiscalYearId)
    {
        if (companyId == Guid.Empty || fiscalYearId == Guid.Empty) return null;
        if (!await db.Query<Company>().AnyAsync(x => x.Id == companyId)) return null;
        return await db.Query<FiscalYear>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId && !x.IsClosed);
    }

    private async Task<string?> ValidateLinesAsync(Guid companyId, List<VoucherLineInput> lines)
    {
        var accounts = await db.Query<AccountingAccount>().AsNoTracking()
            .Where(x => x.CompanyId == companyId).ToListAsync();
        var byId = accounts.ToDictionary(x => x.Id);
        var personIds = lines.Where(x => x.PersonId.HasValue).Select(x => x.PersonId!.Value).Distinct().ToList();
        var allowedPersonIds = await db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Roles != PersonRoles.None && personIds.Contains(x.PersonId))
            .Select(x => x.PersonId).ToListAsync();
        var allowed = allowedPersonIds.ToHashSet();
        for (int index = 0; index < lines.Count; index++)
        {
            var l = lines[index];
            int row = index + 1;
            if (l.AccountId is not Guid accountId || !byId.TryGetValue(accountId, out var account)
                || !account.IsActive || AccountCatalogService.GetLevel(account, accounts) != 3)
                return $"ردیف {row}: یک حساب معین فعال از همین شرکت انتخاب کنید.";
            if (l.PersonId is Guid p && !allowed.Contains(p))
                return $"ردیف {row}: تفصیلی شخص در شرکت انتخاب‌شده معتبر نیست.";
            if (l.Debit < 0 || l.Credit < 0 || (l.Debit == 0 && l.Credit == 0)
                || (l.Debit > 0 && l.Credit > 0))
                return $"ردیف {row}: فقط یک مبلغ مثبت در بدهکار یا بستانکار وارد کنید.";
            // مبنای ذخیره تومان است؛ رقم کسری را بدون اطلاع کاربر گرد نمی‌کنیم.
            if (!MoneyAmount.IsWholeToman(l.Debit) || !MoneyAmount.IsWholeToman(l.Credit))
                return $"ردیف {row}: مبلغ باید عدد صحیح به تومان باشد (بدون اعشار).";
            if ((l.Description ?? "").Trim().Length > 500)
                return $"ردیف {row}: شرح ردیف بیش از ۵۰۰ کاراکتر است.";
        }
        return null;
    }

    private static string NormalizeNumber(string s) => s.TrimStart('0') is { Length: > 0 } n ? n : "0";

    public static string NextNumber(IEnumerable<string> values)
    {
        BigInteger max = BigInteger.Zero;
        foreach (var value in values)
        {
            if (BigInteger.TryParse(value, CultureInfo.InvariantCulture, out var n) && n > max)
                max = n;
        }
        return (max + 1).ToString(CultureInfo.InvariantCulture);
    }
}
