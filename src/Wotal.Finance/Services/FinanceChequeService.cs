using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed class ChequeEditInput
{
    public Guid? Id { get; set; }
    public Guid RowStamp { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public ChequeDirection Direction { get; set; } = ChequeDirection.Received;
    public Guid? PersonId { get; set; }
    public string ChequeNumber { get; set; } = "";
    public string? SayadiId { get; set; }
    public Guid? BankId { get; set; }
    public string BankName { get; set; } = "";
    public string? BranchName { get; set; }
    public string? AccountReference { get; set; }
    public decimal? AmountToman { get; set; }
    public DateTime? DocumentDate { get; set; } = DateTime.Today;
    public DateTime? DueDate { get; set; }
    public DateTime? SettlementDate { get; set; }
    public ChequeStatus Status { get; set; } = ChequeStatus.Received;
    public string? Description { get; set; }
}

/// <summary>
/// عملیات چک در لایه سرویس، بدون وابستگی به Blazor. در آپدیت ۲۱ وضعیت‌ها
/// فقط برای پیگیری هستند؛ ثبت سند خودکار و هشدار زمان‌بندی به این فاز تعلق ندارند.
/// </summary>
public sealed class FinanceChequeService(IWotalDb db, NumericCodeService codes, ICurrentContext current, FinanceChequeVoucherService drafts)
{
    public Task<List<FinanceBank>> BanksAsync() =>
        db.Query<FinanceBank>().AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).ToListAsync();

    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    public Task<List<Person>> PersonsAsync(Guid companyId) =>
        db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Roles != PersonRoles.None)
            .Select(x => x.Person).OrderBy(x => x.Name).ToListAsync();

    public Task<List<FinanceCheque>> ListAsync(Guid companyId, ChequeDirection direction) =>
        db.Query<FinanceCheque>().AsNoTracking().Include(x => x.Person)
            .Where(x => x.CompanyId == companyId && x.Direction == direction)
            .OrderBy(x => x.DueDate).ThenBy(x => x.Code).ToListAsync();

    public Task<FinanceCheque?> FindAsync(Guid companyId, Guid id) =>
        db.Query<FinanceCheque>().AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id);

    public Task<bool> HasPersonUsageAsync(Guid personId) =>
        db.Query<FinanceCheque>().IgnoreQueryFilters().AnyAsync(x => x.PersonId == personId);

    public Task<bool> HasCompanyUsageAsync(Guid companyId) =>
        db.Query<FinanceCheque>().IgnoreQueryFilters().AnyAsync(x => x.CompanyId == companyId);

    public static ChequeEditInput ToInput(FinanceCheque source) => new()
    {
        Id = source.Id, RowStamp = source.RowStamp, CompanyId = source.CompanyId,
        Code = source.Code, Direction = source.Direction, PersonId = source.PersonId,
        ChequeNumber = source.ChequeNumber, SayadiId = source.SayadiId,
        BankId = source.BankId, BankName = source.BankName, BranchName = source.BranchName,
        AccountReference = source.AccountReference, AmountToman = source.AmountToman,
        DocumentDate = source.DocumentDate, DueDate = source.DueDate,
        SettlementDate = source.SettlementDate, Status = source.Status,
        Description = source.Description
    };

    public async Task<string?> EditBlockReasonAsync(Guid companyId, Guid chequeId)
    {
        if (await db.Query<InvoiceChequeAllocation>().AnyAsync(a =>
            a.CompanyId == companyId && a.ChequeId == chequeId && !a.IsDeleted))
            return "این چک تخصیص فعال دارد. ابتدا تمام تخصیص‌های آن را از فاکتورها حذف کنید.";
        if (await db.Query<FinanceChequeVoucher>().AnyAsync(v =>
            v.CompanyId == companyId && v.ChequeId == chequeId && !v.IsDeleted))
            return "برای این چک سند حسابداری ثبت شده است و ویرایش چک مجاز نیست.";
        return null;
    }

    public async Task<(Guid? Id, string? Error)> SaveAsync(ChequeEditInput input)
    {
        if (input.Id == null && input.Direction != ChequeDirection.Received)
            return await SaveCoreAsync(input);

        Guid? savedId = null;
        var error = await db.RunAtomicAsync(async () =>
        {
            if (input.Id is Guid id)
            {
                var reason = await EditBlockReasonAsync(input.CompanyId, id);
                if (reason != null) return reason;
            }
            else if (input.Status is not (ChequeStatus.Received or ChequeStatus.Deposited))
                return "ابتدا دریافت چک را ثبت کنید و سپس عملیات تعیین تکلیف را انجام دهید.";

            var result = await SaveCoreAsync(input);
            if (result.Error != null || result.Id == null) return result.Error ?? "چک ذخیره نشد.";
            savedId = result.Id;
            if (input.Direction != ChequeDirection.Received) return null;
            if (current.FiscalYearId is not Guid year) return "سال مالی را انتخاب کنید.";
            return await EnsureDraft(input.CompanyId, year, result.Id.Value, ChequeVoucherEvent.Registration, null);
        });
        return error == null ? (savedId, null) : (null, error);
    }

    private async Task<(Guid? Id, string? Error)> SaveCoreAsync(ChequeEditInput input)
    {
        if (input.CompanyId == Guid.Empty ||
            !await db.Query<Company>().AsNoTracking().AnyAsync(x => x.Id == input.CompanyId))
            return (null, "شرکت معتبر انتخاب نشده است.");
        if (input.Direction is not (ChequeDirection.Received or ChequeDirection.Issued))
            return (null, "نوع چک معتبر نیست.");
        if (!ChequeLabels.AllowedStatuses(input.Direction).Contains(input.Status))
            return (null, "وضعیت انتخاب‌شده با نوع چک مطابقت ندارد.");
        if (input.PersonId is not Guid personId || personId == Guid.Empty ||
            !await db.Query<PersonCompanyRole>().AsNoTracking().AnyAsync(x =>
                x.CompanyId == input.CompanyId && x.PersonId == personId && x.Roles != PersonRoles.None))
            return (null, "شخص مرتبط باید از اشخاص دارای نقش در همان شرکت انتخاب شود.");

        var chequeNumber = Persian.ToEnglish(input.ChequeNumber ?? "").Trim();
        var sayadi = BlankToNull(Persian.ToEnglish(input.SayadiId ?? ""));
        if (!DigitsOnly(chequeNumber) || chequeNumber.Length > 40)
            return (null, "شماره بانکی چک الزامی است و باید فقط عدد (حداکثر ۴۰ رقم) باشد.");
        if (sayadi is not null && (!DigitsOnly(sayadi) || sayadi.Length > 32))
            return (null, "شناسه صیادی در صورت ورود باید فقط عدد و حداکثر ۳۲ رقم باشد.");
        if (input.BankId is not Guid selectedBankId || selectedBankId == Guid.Empty)
            return (null, "بانک صادرکننده چک را از فهرست بانک‌ها انتخاب کنید.");
        var bank = await db.Query<FinanceBank>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == selectedBankId && x.IsActive);
        if (bank is null)
            return (null, "بانک انتخاب‌شده معتبر یا فعال نیست.");
        if (input.AmountToman is not decimal amount || amount <= 0 || !MoneyAmount.IsWholeToman(amount))
            return (null, "مبلغ چک باید عدد صحیح مثبت به تومان باشد.");
        if (amount >= 100000000000000000000m)
            return (null, "مبلغ چک بیشتر از ظرفیت مجاز است.");
        if (input.DocumentDate is null || input.DueDate is null)
            return (null, "تاریخ دریافت/صدور و تاریخ سررسید الزامی هستند.");
        if ((input.BranchName ?? "").Trim().Length > 150 ||
            (input.AccountReference ?? "").Trim().Length > 150 ||
            (input.Description ?? "").Trim().Length > 1000)
            return (null, "طول اطلاعات بانک، حساب یا توضیحات بیشتر از حد مجاز است.");

        var isNew = input.Id is null;
        var autoCode = string.IsNullOrWhiteSpace(input.Code);
        // خطای هم‌زمانیِ کد خودکار می‌تواند با محاسبه مجدد EF برطرف شود.
        for (int attempt = 0; attempt < (isNew && autoCode ? 3 : 1); attempt++)
        {
            var result = await codes.ResolveAsync<FinanceCheque>(
                autoCode ? null : input.Code, input.Id,
                x => x.CompanyId == input.CompanyId);
            if (!result.IsValid) return (null, result.Error);
            try
            {
                FinanceCheque cheque;
                if (isNew)
                {
                    cheque = new FinanceCheque { CompanyId = input.CompanyId };
                    db.Add(cheque);
                }
                else
                {
                    cheque = await db.Query<FinanceCheque>()
                        .FirstOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == input.CompanyId)
                        ?? throw new InvalidOperationException("چک موردنظر پیدا نشد.");
                    if (cheque.RowStamp != input.RowStamp)
                        return (null, "اطلاعات این چک در جای دیگری تغییر کرده است؛ دوباره باز کنید.");

                }
                cheque.Code = result.Value!;
                cheque.Direction = input.Direction;
                cheque.PersonId = personId;
                cheque.ChequeNumber = chequeNumber;
                cheque.SayadiId = sayadi;
                cheque.BankId = bank.Id;
                cheque.BankName = bank.Name; // نام بانکِ هنگام ثبت، برای نگهداری سوابق
                cheque.BranchName = BlankToNull(input.BranchName);
                cheque.AccountReference = BlankToNull(input.AccountReference);
                cheque.AmountToman = amount;
                cheque.DocumentDate = input.DocumentDate.Value.Date;
                cheque.DueDate = input.DueDate.Value.Date;
                cheque.SettlementDate = input.SettlementDate?.Date;
                cheque.Status = input.Status;
                cheque.Description = BlankToNull(input.Description);
                await db.SaveChangesAsync();
                return (cheque.Id, null);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return (null, "اطلاعات چک در جای دیگری تغییر کرده است؛ مجدداً فرم را باز کنید.");
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (isNew && autoCode && attempt < 2) continue;
                return (null, "ثبت چک انجام نشد؛ کد داخلی تکراری یا اطلاعات مرتبط نامعتبر است.");
            }
            catch (InvalidOperationException ex)
            {
                db.ResetTracking();
                return (null, ex.Message);
            }
        }
        return (null, "تخصیص کد خودکار انجام نشد؛ دوباره تلاش کنید.");
    }

    public async Task<string?> DeleteAsync(Guid companyId, Guid id)
    {
        var cheque = await db.Query<FinanceCheque>()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (cheque is null) return "چک پیدا نشد.";
        if (await db.Query<InvoiceChequeAllocation>().AnyAsync(x => x.ChequeId == id)) return "چک به فاکتور تخصیص یافته است.";
        if (await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.CompanyId == companyId && x.ChequeId == id))
            return "چک دارای سند حسابداری است و قابل حذف نیست؛ ابتدا اسناد پیش‌نویس مرتبط را بررسی کنید.";
        // حذف نرم: شماره و کد قبلی برای جلوگیری از تداخل نگه داشته می‌شوند.
        db.Remove(cheque);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException) { db.ResetTracking(); return "چک در جای دیگری تغییر کرده است."; }
        catch (DbUpdateException) { db.ResetTracking(); return "حذف چک انجام نشد."; }
    }

    private async Task<string?> EnsureDraft(Guid company, Guid year, Guid chequeId, ChequeVoucherEvent evt, Guid? bank)
    {
        if (await db.Query<FinanceChequeVoucher>().AnyAsync(x => x.CompanyId == company &&
            x.ChequeId == chequeId && x.Event == evt)) return null;
        var profile = (await drafts.AccountDefaultsAsync(company)).SingleOrDefault(x =>
            x.Direction == ChequeDirection.Received && x.Event == evt);
        var registration = evt == ChequeVoucherEvent.Registration;
        async Task<Guid?> Resolve(AccountUsageRole role)
        {
            var ids = await db.Query<AccountingAccount>().Where(a => a.CompanyId == company && a.IsActive &&
                a.Usages.Any(u => u.Role == role)).Select(a => a.Id).Take(2).ToListAsync();
            return ids.Count == 1 ? ids[0] : null;
        }
        var debit = profile?.DebitAccountId ?? await Resolve(registration ? AccountUsageRole.ReceivedChequeInHand : AccountUsageRole.ReceivedChequeSettlementBank);
        var credit = profile?.CreditAccountId ?? await Resolve(registration ? AccountUsageRole.ReceivedChequeCustomerBalance : AccountUsageRole.ReceivedChequeSettlementClearing);
        if (debit == null || credit == null) return "برای این رویداد، حساب معین یکتا یا الگوی حساب پیش‌فرض شرکت را تعیین کنید.";
        var result = await drafts.CreateDraftAsync(new ChequeVoucherDraftInput { CompanyId = company,
            FiscalYearId = year, ChequeId = chequeId, Event = evt, BankAccountId = bank,
            DebitAccountId = debit, CreditAccountId = credit });
        return result.Error;
    }

    public Task<string?> CollectAsync(Guid company, Guid year, Guid id, Guid stamp, DateTime date, Guid? bank) =>
        db.RunAtomicAsync(async () =>
        {
            var cheque = await db.Query<FinanceCheque>().SingleOrDefaultAsync(c => c.CompanyId == company && c.Id == id);
            if (cheque == null || cheque.RowStamp != stamp) return "چک تغییر کرده است. دفتر چک را بازخوانی کنید.";
            if (cheque.Direction != ChequeDirection.Received || cheque.Status is not (ChequeStatus.Received or ChequeStatus.Deposited or ChequeStatus.Collected))
                return "این وضعیت چک برای وصول مجاز نیست.";
            if (await db.Query<FinanceChequeVoucher>().AnyAsync(v => v.CompanyId == company && v.ChequeId == id &&
                v.Event == ChequeVoucherEvent.Reversal)) return "چک سند اصلاحی دارد.";
            var day = cheque.Status == ChequeStatus.Collected ? cheque.SettlementDate?.Date ?? date.Date : date.Date;
            if (day < cheque.DocumentDate.Date || !await db.Query<FiscalYear>().AnyAsync(y => y.CompanyId == company &&
                y.Id == year && !y.IsClosed && y.StartDate <= day && y.EndDate >= day))
                return "تاریخ وصول باید در سال مالی باز و از تاریخ دریافت چک به بعد باشد.";
            var error = await EnsureDraft(company, year, id, ChequeVoucherEvent.Registration, null);
            if (error != null) return error;
            if (cheque.Status != ChequeStatus.Collected || cheque.SettlementDate == null)
            {
                cheque.Status = ChequeStatus.Collected;
                cheque.SettlementDate = day;
                await db.SaveChangesAsync();
            }
            return await EnsureDraft(company, year, id, ChequeVoucherEvent.Settlement, bank);
        });

    private static bool IsTerminal(ChequeStatus status) => status is ChequeStatus.Returned or ChequeStatus.Cancelled or ChequeStatus.IssuedBounced or ChequeStatus.ReceivedBounced;

    public Task<string?> ReverseAsync(Guid company, Guid year, Guid id, Guid stamp, ChequeStatus status, DateTime date) =>
        db.RunAtomicAsync(async () =>
        {
            db.ResetTracking();
            var cheque = await db.Query<FinanceCheque>().SingleOrDefaultAsync(x => x.CompanyId == company && x.Id == id);
            if (cheque == null || cheque.RowStamp != stamp || IsTerminal(cheque.Status)) return "چک تغییر کرده یا قبلاً تعیین تکلیف شده است.";
            if (!IsTerminal(status) || !ChequeLabels.AllowedStatuses(cheque.Direction).Contains(status)) return "نوع عملیات معتبر نیست.";
            if (date.Date < cheque.DocumentDate.Date || !await db.Query<FiscalYear>().AnyAsync(x => x.CompanyId == company &&
                x.Id == year && !x.IsClosed && x.StartDate <= date.Date && x.EndDate >= date.Date)) return "تاریخ رویداد باید در سال مالی باز و پس از ثبت چک باشد.";
            var links = await db.Query<FinanceChequeVoucher>().Include(x => x.Voucher).ThenInclude(v => v.Lines)
                .Where(x => x.CompanyId == company && x.ChequeId == id).ToListAsync();
            if (links.Any(x => x.Event == ChequeVoucherEvent.Reversal || x.EventDate > date.Date) || cheque.SettlementDate?.Date > date.Date)
                return "تاریخ یا ترتیب رویداد معتبر نیست.";
            if (links.Count > 0)
            {
                var description = $"{ChequeLabels.Status(status)} · چک {cheque.ChequeNumber}";
                var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().Where(x => x.CompanyId == company && x.FiscalYearId == year)
                    .Select(x => x.Number).ToListAsync();
                var voucher = new AccountingVoucher { CompanyId = company, FiscalYearId = year, Number = AccountingVoucherService.NextNumber(numbers),
                    Description = description, DocumentDate = date.Date, SourceModule = "Cheque", SourceEvent = "Reversal", SourceRecordId = id };
                foreach (var line in links.OrderByDescending(x => x.Event).SelectMany(x => x.Voucher.Lines.OrderBy(l => l.RowNumber)))
                    voucher.Lines.Add(new AccountingVoucherLine { RowNumber = voucher.Lines.Count + 1, AccountId = line.AccountId,
                        PersonId = line.PersonId, Debit = line.Credit, Credit = line.Debit, Description = description });
                db.Add(voucher);
                db.Add(new FinanceChequeVoucher { CompanyId = company, ChequeId = id, Event = ChequeVoucherEvent.Reversal,
                    EventDate = date.Date, AmountToman = cheque.AmountToman, VoucherId = voucher.Id });
            }
            cheque.Status = status;
            cheque.SettlementDate = date.Date;
            await db.SaveChangesAsync();
            return null;
        });

    private static string? BlankToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool DigitsOnly(string value) =>
        value.Length > 0 && value.All(c => c is >= '0' and <= '9');
}
