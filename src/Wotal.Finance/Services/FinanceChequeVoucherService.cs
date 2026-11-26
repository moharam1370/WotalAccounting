using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed class ChequeVoucherDraftInput
{
    public Guid CompanyId { get; set; }
    public Guid ChequeId { get; set; }
    public ChequeVoucherEvent Event { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid? BankAccountId { get; set; }
    public Guid? DebitAccountId { get; set; }
    public Guid? CreditAccountId { get; set; }
    public string? Description { get; set; }
}

/// <summary>
/// فقط تولید سند پیش‌نویس به درخواست حسابدار؛ قطعی‌کردن از سرویس موجود اسناد انجام می‌شود.
/// ثبت سرآیند، دو ردیف و ارتباط رویداد در یک SaveChanges واحد اتمیک است.
/// </summary>
public sealed class FinanceChequeVoucherService(IWotalDb db, ICurrentContext? context = null)
{
    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    public Task<List<FinanceCheque>> ChequesAsync(Guid companyId, ChequeDirection direction) =>
        db.Query<FinanceCheque>().AsNoTracking().Include(x => x.Person)
            .Where(x => x.CompanyId == companyId && x.Direction == direction)
            .OrderByDescending(x => x.DocumentDate).ToListAsync();

    public Task<List<FiscalYear>> FiscalYearsAsync(Guid companyId) =>
        db.Query<FiscalYear>().AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.StartDate).ToListAsync();

    public Task<List<AccountingAccount>> AccountsAsync(Guid companyId) =>
        db.Query<AccountingAccount>().AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).ToListAsync();

    public Task<List<FinanceBankAccount>> BankAccountsAsync(Guid companyId) =>
        db.Query<FinanceBankAccount>().AsNoTracking().Include(x => x.Bank)
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code).ToListAsync();

    /// <summary>دریافت چهار الگوی اختیاری یک شرکت؛ شناسهٔ حساب‌های تنظیم‌شده خام برمی‌گردد.</summary>
    public Task<List<FinanceChequeAccountDefault>> AccountDefaultsAsync(Guid companyId) =>
        db.Query<FinanceChequeAccountDefault>().AsNoTracking()
            .Where(x => x.CompanyId == companyId).ToListAsync();

    /// <summary>
    /// ثبت صریح الگوی حساب، فقط پس از درخواست حسابدار؛ به ایجاد یا قطعی‌شدن سند وابسته نیست.
    /// حساب‌ها باید فعال، معین، متفاوت و متعلق به همان شرکت باشند.
    /// </summary>
    public async Task<string?> SaveAccountDefaultsAsync(Guid companyId, ChequeDirection direction,
        ChequeVoucherEvent evt, Guid? debitAccountId, Guid? creditAccountId)
    {
        if (companyId == Guid.Empty ||
            direction is not (ChequeDirection.Received or ChequeDirection.Issued) ||
            evt is not (ChequeVoucherEvent.Registration or ChequeVoucherEvent.Settlement))
            return "شرکت یا نوع رویداد چک معتبر نیست.";
        if (debitAccountId is not Guid debit || creditAccountId is not Guid credit || debit == credit)
            return "برای الگوی پیش‌فرض باید دو حساب معین متفاوت انتخاب شوند.";
        var accounts = await AccountsAsync(companyId);
        if (!IsPostingAccount(debit, accounts) || !IsPostingAccount(credit, accounts))
            return "فقط حساب‌های معین فعال شرکت را می‌توان به‌عنوان پیش‌فرض ذخیره کرد.";
        try
        {
            var row = await db.Query<FinanceChequeAccountDefault>().FirstOrDefaultAsync(x =>
                x.CompanyId == companyId && x.Direction == direction && x.Event == evt);
            if (row is null)
            {
                row = new FinanceChequeAccountDefault
                {
                    CompanyId = companyId, Direction = direction, Event = evt
                };
                db.Add(row);
            }
            row.DebitAccountId = debit;
            row.CreditAccountId = credit;
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return "حساب‌های پیش‌فرض هم‌زمان تغییر کردند؛ دیالوگ را مجدداً باز کنید.";
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "ذخیرهٔ پیش‌فرض انجام نشد؛ احتمالاً تنظیم مشابهی هم‌زمان ذخیره شده است.";
        }
    }

    public Task<List<FinanceChequeVoucher>> LinksAsync(Guid companyId) =>
        VisibleLinks(companyId).ToListAsync();

    public Task<List<FinanceChequeVoucher>> LinksForChequeAsync(Guid companyId, Guid chequeId) =>
        VisibleLinks(companyId).Where(x => x.ChequeId == chequeId).ToListAsync();

    private IQueryable<FinanceChequeVoucher> VisibleLinks(Guid companyId)
    {
        var yearId = context?.FiscalYearId;
        return db.Query<FinanceChequeVoucher>().AsNoTracking().Include(x => x.Voucher)
            .Where(x => x.CompanyId == companyId && (yearId == null || x.Voucher.FiscalYearId == yearId));
    }

    public static DateTime? EventDate(FinanceCheque cheque, ChequeVoucherEvent evt) => evt switch
    {
        ChequeVoucherEvent.Registration => cheque.DocumentDate.Date,
        ChequeVoucherEvent.Settlement when cheque.Status is ChequeStatus.Collected or ChequeStatus.Cleared
            => cheque.SettlementDate?.Date,
        _ => null
    };

    public async Task<(Guid? VoucherId, string? Error)> CreateDraftAsync(ChequeVoucherDraftInput input)
    {
        if (input.CompanyId == Guid.Empty || input.ChequeId == Guid.Empty)
            return (null, "شرکت و چک معتبر انتخاب کنید.");
        if (input.Event is not (ChequeVoucherEvent.Registration or ChequeVoucherEvent.Settlement))
            return (null, "نوع رویداد چک معتبر نیست.");

        var cheque = await db.Query<FinanceCheque>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == input.ChequeId && x.CompanyId == input.CompanyId);
        if (cheque is null) return (null, "چک در شرکت انتخاب‌شده پیدا نشد.");
        if (cheque.Status is ChequeStatus.Cancelled or ChequeStatus.Returned or ChequeStatus.IssuedBounced or ChequeStatus.ReceivedBounced)
            return (null, "برای چک برگشتی، مسترد یا باطل‌شده سند جدید ایجاد نمی‌شود.");
        if (!MoneyAmount.IsWholeToman(cheque.AmountToman) || cheque.AmountToman <= 0)
            return (null, "مبلغ چک معتبر نیست.");
        var eventDate = EventDate(cheque, input.Event);
        if (eventDate is null)
            return (null, "برای سند وصول/پاس، چک باید وصول‌شده/پاس‌شده باشد و تاریخ واقعی تعیین تکلیف داشته باشد.");
        // کنترل دوگانه: ارتباط قدیمی چک + شناسه عمومی منشأ روی سند حسابداری.
        // مانع سند دوباره حتی اگر محدودیت لایه UI دور زده شود.
        var sourceKey = AccountingSourceKey.ForCheque(cheque.Id, input.Event);
        if (await db.Query<FinanceChequeVoucher>().AsNoTracking().AnyAsync(x =>
            x.CompanyId == input.CompanyId && x.ChequeId == input.ChequeId && x.Event == input.Event) ||
            await db.Query<AccountingVoucher>().AsNoTracking().AnyAsync(x =>
                x.CompanyId == input.CompanyId && x.SourceModule == sourceKey.Module &&
                x.SourceEvent == sourceKey.Event && x.SourceRecordId == sourceKey.RecordId))
            return (null, "برای این رویداد چک قبلاً سند حسابداری ساخته شده است؛ ابتدا آن را بررسی کنید.");

        var year = await db.Query<FiscalYear>().AsNoTracking().FirstOrDefaultAsync(x =>
            x.Id == input.FiscalYearId && x.CompanyId == input.CompanyId && !x.IsClosed);
        if (year is null) return (null, "سال مالی معتبر و باز انتخاب کنید.");
        if (eventDate.Value < year.StartDate.Date || eventDate.Value > year.EndDate.Date)
            return (null, "تاریخ واقعی رویداد داخل سال مالی انتخاب‌شده نیست؛ سال مالی درست را انتخاب کنید.");

        if (input.DebitAccountId is not Guid debitId || input.CreditAccountId is not Guid creditId || debitId == creditId)
            return (null, "دو حساب معین متفاوت برای بدهکار و بستانکار انتخاب کنید.");
        var accounts = await AccountsAsync(input.CompanyId);
        if (!IsPostingAccount(debitId, accounts) || !IsPostingAccount(creditId, accounts))
            return (null, "حساب‌های بدهکار و بستانکار باید معین فعال از همان شرکت باشند.");
        if ((input.Description ?? "").Trim().Length > 1000)
            return (null, "شرح سند بیش از ۱۰۰۰ کاراکتر است.");

        Guid? bankAccountId = null;
        if (input.Event == ChequeVoucherEvent.Settlement)
        {
            if (input.BankAccountId is not Guid id || !await db.Query<FinanceBankAccount>().AsNoTracking()
                .AnyAsync(x => x.Id == id && x.CompanyId == input.CompanyId && x.IsActive))
                return (null, "برای وصول/پاس، حساب بانکی فعال شرکت را انتخاب کنید.");
            bankAccountId = input.BankAccountId;
        }

        // به روزرسانی شماره تنها در محدوده شرکت و سال مالی؛ برخورد هم‌زمانی تا سه بار تکرار می‌شود.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == input.CompanyId && x.FiscalYearId == input.FiscalYearId)
                .Select(x => x.Number).ToListAsync();
            BigInteger max = BigInteger.Zero;
            foreach (var number in numbers)
                if (BigInteger.TryParse(number, CultureInfo.InvariantCulture, out var n) && n > max) max = n;
            var next = (max + 1).ToString(CultureInfo.InvariantCulture);
            if (next.Length > 20) return (null, "ظرفیت شماره سند این سال مالی تکمیل شده است.");

            var name = cheque.Direction == ChequeDirection.Received ? "دریافتی" : "پرداختی";
            var action = input.Event == ChequeVoucherEvent.Registration ? "ثبت اولیه" :
                cheque.Direction == ChequeDirection.Received ? "وصول" : "پاس‌شدن";
            var note = $"{action} چک {name} شماره {cheque.ChequeNumber}";
            var voucher = new AccountingVoucher
            {
                CompanyId = input.CompanyId, FiscalYearId = year.Id,
                Number = next, DocumentDate = eventDate.Value, Status = VoucherStatus.Draft,
                SourceModule = sourceKey.Module, SourceEvent = sourceKey.Event,
                SourceRecordId = sourceKey.RecordId,
                Description = string.IsNullOrWhiteSpace(input.Description) ? note : input.Description.Trim()
            };
            var debtorPerson = input.Event == ChequeVoucherEvent.Registration && cheque.Direction == ChequeDirection.Issued
                ? (Guid?)cheque.PersonId : null;
            var creditorPerson = input.Event == ChequeVoucherEvent.Registration && cheque.Direction == ChequeDirection.Received
                ? (Guid?)cheque.PersonId : null;
            var link = new FinanceChequeVoucher
            {
                CompanyId = input.CompanyId, ChequeId = cheque.Id, Event = input.Event,
                EventDate = eventDate.Value, AmountToman = cheque.AmountToman,
                VoucherId = voucher.Id, BankAccountId = bankAccountId
            };
            db.Update(cheque); // Check the original row stamp when saving the event.
            db.Add(voucher);
            db.Add(new AccountingVoucherLine
            {
                VoucherId = voucher.Id, RowNumber = 1, AccountId = debitId, PersonId = debtorPerson,
                Debit = cheque.AmountToman, Credit = 0, Description = note
            });
            db.Add(new AccountingVoucherLine
            {
                VoucherId = voucher.Id, RowNumber = 2, AccountId = creditId, PersonId = creditorPerson,
                Debit = 0, Credit = cheque.AmountToman, Description = note
            });
            db.Add(link);
            try
            {
                await db.SaveChangesAsync();
                return (voucher.Id, null);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return (null, "اطلاعات هم‌زمان تغییر کرده‌اند؛ صفحه را تازه‌سازی کنید.");
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (await db.Query<FinanceChequeVoucher>().AsNoTracking().AnyAsync(x =>
                    x.CompanyId == input.CompanyId && x.ChequeId == cheque.Id && x.Event == input.Event) ||
                    await db.Query<AccountingVoucher>().AsNoTracking().AnyAsync(x =>
                        x.CompanyId == input.CompanyId && x.SourceModule == sourceKey.Module &&
                        x.SourceEvent == sourceKey.Event && x.SourceRecordId == sourceKey.RecordId))
                    return (null, "این رویداد توسط کاربر دیگری سنددار شد؛ اطلاعات را تازه‌سازی کنید.");
                if (attempt == 2) return (null, "ساخت پیش‌نویس ناموفق بود؛ شماره سند و اطلاعات مرتبط را بررسی کنید.");
            }
        }
        return (null, "ایجاد پیش‌نویس ناموفق بود.");
    }

    private static bool IsPostingAccount(Guid id, List<AccountingAccount> accounts) =>
        accounts.Any(x => x.Id == id && x.IsActive && AccountCatalogService.GetLevel(x, accounts) == 3);
}
