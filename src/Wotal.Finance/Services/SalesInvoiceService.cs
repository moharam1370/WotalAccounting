using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

public sealed class ServiceSaleInput
{
    // در تلاش مجدد همان فرم، شناسه درخواست حفظ می‌شود.
    public Guid Id { get; } = Guid.CreateVersion7();
    public Guid CompanyId { get; init; }
    public Guid FiscalYearId { get; init; }
    public DateTime InvoiceDate { get; set; }
    public Guid? CustomerId { get; set; }
    public string ServiceDescription { get; set; } = "";
    public decimal? AmountToman { get; set; }
}

public sealed class SalesInvoiceService(IWotalDb db, AccountingVoucherService vouchers)
{
    public Task<List<SalesInvoice>> ListAsync(Guid companyId, Guid fiscalYearId) =>
        db.Query<SalesInvoice>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.FiscalYearId == fiscalYearId)
            .Include(x => x.Customer).Include(x => x.Voucher)
            .OrderByDescending(x => x.InvoiceDate).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .ToListAsync();

    private IQueryable<PersonCompanyRole> CustomerRoles(Guid companyId) =>
        db.Query<PersonCompanyRole>().AsNoTracking().Where(x =>
            x.CompanyId == companyId && (x.Roles & PersonRoles.Customer) != PersonRoles.None);

    public Task<List<Person>> CustomersAsync(Guid companyId) =>
        CustomerRoles(companyId).Select(x => x.Person).OrderBy(x => x.Name).ToListAsync();

    public async Task<(Guid? VoucherId, string? Error)> RegisterAsync(ServiceSaleInput input)
    {
        var description = (input.ServiceDescription ?? "").Trim();
        if (description.Length is 0 or > 300)
            return (null, "شرح خدمت را با حداکثر ۳۰۰ کاراکتر وارد کنید.");
        if (input.AmountToman is not decimal amount || amount <= 0 ||
            amount > 999_999_999_999_999_999m || !MoneyAmount.IsWholeToman(amount))
            return (null, "مبلغ خدمت باید عدد صحیح مثبت به تومان و حداکثر ۱۸ رقم باشد.");
        if (input.CustomerId is not Guid customerId)
            return (null, "مشتری را انتخاب کنید.");

        var registered = await FindRegistrationAsync(input, description, amount, customerId);
        if (registered is { } previous) return previous;

        if (!await CustomerRoles(input.CompanyId).AnyAsync(x => x.PersonId == customerId))
            return (null, "شخص انتخاب‌شده در این شرکت نقش مشتری ندارد.");

        var accounts = await vouchers.AccountsAsync(input.CompanyId);
        var receivable = accounts.Find(x => x.Code == AccountCatalogService.TradeReceivablesCode);
        var revenue = accounts.Find(x => x.Code == AccountCatalogService.ServiceRevenueCode);
        if (receivable is not { IsActive: true, Nature: AccountNature.Debit } ||
            revenue is not { IsActive: true, Nature: AccountNature.Credit } ||
            AccountCatalogService.GetLevel(receivable, accounts) != 3 ||
            AccountCatalogService.GetLevel(revenue, accounts) != 3)
        {
            return (null, "حساب‌های پیش‌فرض فروش خدمت در کدینگ این شرکت آماده نیستند. " +
                $"حسابدار باید معین‌های فعال دریافتنی تجاری ({AccountCatalogService.TradeReceivablesCode}) و " +
                $"درآمد خدمات ({AccountCatalogService.ServiceRevenueCode}) را بررسی کند.");
        }

        var invoice = new SalesInvoice
        {
            Id = input.Id, CompanyId = input.CompanyId, FiscalYearId = input.FiscalYearId,
            CustomerId = customerId, InvoiceDate = input.InvoiceDate.Date,
            ServiceDescription = description, AmountToman = amount
        };
        var voucher = new VoucherEditInput
        {
            CompanyId = invoice.CompanyId, FiscalYearId = invoice.FiscalYearId, DocumentDate = invoice.InvoiceDate,
            Lines =
            [
                new() { AccountId = receivable.Id, PersonId = customerId, Debit = amount, Description = description },
                new() { AccountId = revenue.Id, Credit = amount, Description = description }
            ]
        };

        var result = await vouchers.SaveSaleDraftAsync(voucher, invoice);
        if (result.Error is null) return result;

        // ممکن است همان درخواست از یک نشست دیگر زودتر ذخیره شده باشد.
        return await FindRegistrationAsync(input, description, amount, customerId) ?? result;
    }

    private async Task<(Guid? VoucherId, string? Error)?> FindRegistrationAsync(ServiceSaleInput input,
        string description, decimal amount, Guid customerId)
    {
        var existing = await db.Query<SalesInvoice>().IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == input.CompanyId);
        if (existing is null) return null;

        if (!existing.IsDeleted && existing.FiscalYearId == input.FiscalYearId &&
            existing.CustomerId == customerId && existing.InvoiceDate == input.InvoiceDate.Date &&
            existing.AmountToman == amount && existing.ServiceDescription == description &&
            await db.Query<AccountingVoucher>().AsNoTracking().AnyAsync(x => x.Id == existing.VoucherId))
            return (existing.VoucherId, null);

        return (null, "این درخواست قبلاً ثبت شده است. فهرست فاکتورها را بررسی کنید.");
    }
}
