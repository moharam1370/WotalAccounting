using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed record InvoiceChequeInfo(string Number, Guid Person, decimal Total, decimal Cash = 0);
public sealed record LinkedInvoice(string Code, decimal Amount);
public sealed record ChequeChoice(Guid Id, string Number, decimal Available);

public sealed class InvoiceChequeService(IWotalDb db, ICurrentContext current)
{
    private IQueryable<InvoiceChequeAllocation> Allocations => db.Query<InvoiceChequeAllocation>()
        .Where(x => x.CompanyId == current.CompanyId);
    private IQueryable<InvoiceChequeAllocation> ForInvoice(Guid id, bool sale) =>
        sale ? Allocations.Where(x => x.SaleId == id) : Allocations.Where(x => x.PurchaseId == id);

    private IQueryable<AccountingVoucherLine> CashLines(Guid id, bool sale) =>
        db.Query<AccountingVoucherLine>().Where(l => l.Voucher.CompanyId == current.CompanyId &&
            l.Voucher.FiscalYearId == current.FiscalYearId && l.Voucher.SourceRecordId == id &&
            l.Voucher.SourceModule == (sale ? "SaleCash" : "PurchaseCash"));

    public Task<string?> PayCashAsync(Guid id, bool sale, Guid request, decimal amount, DateTime day) =>
        db.RunAtomicAsync(async () =>
        {
            if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year)
                return "شرکت و سال مالی را انتخاب کنید.";
            var invoice = await InvoiceAsync(id,sale);
            if (invoice == null) return "فاکتور پیدا نشد.";
            var eventKey = request.ToString("N");
            if (await CashLines(id,sale).AnyAsync(l => l.Voucher.SourceEvent == eventKey)) return null;
            var invoiceDate = sale
                ? await db.Query<GoodsSale>().Where(i => i.Id == id).Select(i => i.InvoiceDate ?? i.Date).SingleAsync()
                : await db.Query<PurchaseInvoice>().Where(i => i.Id == id).Select(i => i.Date).SingleAsync();
            if (day.Date < invoiceDate.Date || !await db.Query<FiscalYear>().AnyAsync(y => y.CompanyId == company &&
                y.Id == year && !y.IsClosed && y.StartDate <= day.Date && y.EndDate >= day.Date))
                return "تاریخ تسویه باید در سال مالی باز و از تاریخ فاکتور به بعد باشد.";
            var covered = await ForInvoice(id,sale).Where(a => Effective.Contains(a.Cheque.Status)).SumAsync(a => (decimal?)a.Amount) ?? 0;
            if (amount <= 0 || !MoneyAmount.IsWholeToman(amount))
                return "مبلغ را به تومان صحیح و بیشتر از صفر وارد کنید.";
            async Task<Guid?> Account(AccountUsageRole role)
            {
                var ids = await db.Query<AccountingAccount>().Where(a => a.CompanyId == company && a.IsActive &&
                    a.Usages.Any(u => u.Role == role) && !db.Query<AccountingAccount>().Any(c => c.ParentId == a.Id))
                    .Select(a => a.Id).Take(2).ToListAsync();
                return ids.Count == 1 ? ids[0] : null;
            }
            var debit = await Account(sale ? AccountUsageRole.CashReceipt : AccountUsageRole.SupplierPaymentPayable);
            var credit = await Account(sale ? AccountUsageRole.CustomerReceiptReceivable : AccountUsageRole.CashPayment);
            if (debit == null || credit == null || debit == credit) return "کاربرد حساب صندوق و حساب طرف مقابل را در کدینگ بررسی کنید.";
            var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().Where(v => v.CompanyId == company &&
                v.FiscalYearId == year).Select(v => v.Number).ToListAsync();
            var note = $"{(sale ? "دریافت" : "پرداخت")} نقدی بابت فاکتور {invoice.Number}";
            var voucher = new AccountingVoucher { CompanyId = company, FiscalYearId = year, DocumentDate = day.Date,
                Number = Wotal.Finance.Services.AccountingVoucherService.NextNumber(numbers), Description = note,
                SourceModule = sale ? "SaleCash" : "PurchaseCash", SourceRecordId = id, SourceEvent = eventKey,
            };
            var applied = Math.Min(amount, Math.Max(0m, invoice.Total - invoice.Cash - covered));
            void AddPair(int row, decimal value, string description)
            {
                voucher.Lines.Add(new() { RowNumber = row, AccountId = debit.Value, Debit = value,
                    PersonId = sale ? null : invoice.Person, Description = description });
                voucher.Lines.Add(new() { RowNumber = row + 1, AccountId = credit.Value, Credit = value,
                    PersonId = sale ? invoice.Person : null, Description = description });
            }
            if (applied > 0) AddPair(1, applied, note);
            if (amount > applied) AddPair(3, amount - applied, $"علی‌الحساب طرف حساب · {note}");
            db.Add(voucher);
            await db.SaveChangesAsync();
            return null;
        });

    public async Task<InvoiceChequeInfo?> InvoiceAsync(Guid id, bool sale)
    {
        var cash = await CashLines(id, sale).Where(l => l.RowNumber == 1).SumAsync(l => (decimal?)l.Debit) ?? 0m;
        if (sale)
        {
            var row = await db.Query<GoodsSale>().AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x =>
                x.Id == id && x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId && x.VoucherId != null);
            return row == null ? null : new(row.Code, row.CustomerId, row.PayableToman,cash);
        }
        var purchase = await db.Query<PurchaseInvoice>().AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId);
        return purchase == null ? null : new(purchase.Code, purchase.SupplierId, purchase.PayableToman,cash);
    }

    public Task<List<InvoiceChequeAllocation>> RowsAsync(Guid id, bool sale) =>
        ForInvoice(id, sale).AsNoTracking().Include(x => x.Cheque).OrderBy(x => x.Cheque.DueDate).ToListAsync();

    private static readonly ChequeStatus[] Effective = [ChequeStatus.Received, ChequeStatus.Deposited, ChequeStatus.Collected, ChequeStatus.Issued, ChequeStatus.Cleared];
    public static bool IsEffective(ChequeStatus status) => Effective.Contains(status);

    public Task<List<ChequeChoice>> ChoicesAsync(Guid person, bool sale) =>
        (from c in db.Query<FinanceCheque>().AsNoTracking()
         where c.CompanyId == current.CompanyId && c.PersonId == person && Effective.Contains(c.Status)
            && c.Direction == (sale ? ChequeDirection.Received : ChequeDirection.Issued)
         let available = c.AmountToman - (Allocations.Where(x => x.ChequeId == c.Id).Sum(x => (decimal?)x.Amount) ?? 0)
         where available > 0
         orderby c.DueDate
         select new ChequeChoice(c.Id, c.ChequeNumber, available)).ToListAsync();

    public Task<List<LinkedInvoice>> LinkedAsync(Guid cheque, bool sale) =>
        sale ? (from a in Allocations join i in db.Query<GoodsSale>() on a.SaleId equals (Guid?)i.Id
                where a.ChequeId == cheque && i.CompanyId == current.CompanyId && i.FiscalYearId == current.FiscalYearId
                select new LinkedInvoice(i.Code,a.Amount)).ToListAsync()
             : (from a in Allocations join i in db.Query<PurchaseInvoice>() on a.PurchaseId equals (Guid?)i.Id
                where a.ChequeId == cheque && i.CompanyId == current.CompanyId && i.FiscalYearId == current.FiscalYearId
                select new LinkedInvoice(i.Code,a.Amount)).ToListAsync();

    private async Task<string?> AllocationLockAsync(Guid id, bool sale, Guid chequeId)
    {
        if (await db.Query<FinanceChequeVoucher>().AnyAsync(v => v.CompanyId == current.CompanyId &&
            v.ChequeId == chequeId && v.Voucher.Status == VoucherStatus.Posted))
            return "تخصیص قفل است؛ چک سند قطعی دارد.";
        var posted = sale
            ? await db.Query<GoodsSale>().AnyAsync(i => i.CompanyId == current.CompanyId && i.Id == id &&
                db.Query<AccountingVoucher>().Any(v => v.Id == i.VoucherId && v.Status == VoucherStatus.Posted))
            : await db.Query<PurchaseInvoice>().AnyAsync(i => i.CompanyId == current.CompanyId && i.Id == id &&
                i.Voucher.Status == VoucherStatus.Posted);
        return posted ? "تخصیص قفل است؛ سند فاکتور قطعی است." : null;
    }

    public Task<string?> CorrectAsync(Guid id, bool sale, Guid allocationId, Guid expectedStamp, decimal? amount) =>
        db.RunAtomicAsync(async () =>
        {
            var invoice = await InvoiceAsync(id, sale);
            if (invoice == null || !await db.Query<FiscalYear>().AnyAsync(y => y.Id == current.FiscalYearId &&
                y.CompanyId == current.CompanyId && !y.IsClosed))
                return "فاکتور و سال مالی باز لازم است.";
            var row = await ForInvoice(id, sale).Include(a => a.Cheque).SingleOrDefaultAsync(a => a.Id == allocationId);
            if (row == null || row.RowStamp != expectedStamp)
                return "تخصیص تغییر کرده است. اطلاعات را دوباره بررسی کنید.";
            var reason = await AllocationLockAsync(id, sale, row.ChequeId);
            if (reason != null) return reason;
            if (amount is decimal value)
            {
                if (!IsEffective(row.Cheque.Status)) return "وضعیت چک برای ویرایش سهم مجاز نیست.";
                var used = await Allocations.Where(a => a.ChequeId == row.ChequeId && a.Id != row.Id)
                    .SumAsync(a => (decimal?)a.Amount) ?? 0;
                var covered = await ForInvoice(id, sale).Where(a => a.Id != row.Id && Effective.Contains(a.Cheque.Status))
                    .SumAsync(a => (decimal?)a.Amount) ?? 0;
                if (value <= 0 || !MoneyAmount.IsWholeToman(value) || value > row.Cheque.AmountToman - used ||
                    value > invoice.Total - invoice.Cash - covered) return "مبلغ از محدوده مانده چک یا فاکتور خارج است.";
                row.Amount = value;
            }
            else db.Remove(row);
            row.Cheque.RowStamp = Guid.NewGuid();
            await db.SaveChangesAsync();
            return null;
        });

    public Task<string?> AssignAsync(Guid id, bool sale, Guid chequeId, decimal amount) => db.RunAtomicAsync(async () =>
    {
        var invoice = await InvoiceAsync(id,sale);
        if (invoice == null || !await db.Query<FiscalYear>().AnyAsync(x => x.CompanyId == current.CompanyId && x.Id == current.FiscalYearId && !x.IsClosed))
            return "فاکتور صادرشده و سال مالی باز لازم است.";
        var cheque = await db.Query<FinanceCheque>().SingleOrDefaultAsync(x => x.Id == chequeId && x.CompanyId == current.CompanyId);
        if (cheque == null || cheque.PersonId != invoice.Person || !IsEffective(cheque.Status) ||
            cheque.Direction != (sale ? ChequeDirection.Received : ChequeDirection.Issued)) return "چک با فاکتور مطابقت ندارد.";
        var reason = await AllocationLockAsync(id, sale, chequeId);
        if (reason != null) return reason;
        var previous = await ForInvoice(id,sale).SingleOrDefaultAsync(x => x.ChequeId == chequeId);
        if (previous != null) return previous.Amount == amount ? null : "این چک قبلاً به فاکتور تخصیص یافته است.";
        var used = await Allocations.Where(x => x.ChequeId == chequeId).SumAsync(x => (decimal?)x.Amount) ?? 0;
        var covered = await ForInvoice(id,sale).Where(x => Effective.Contains(x.Cheque.Status)).SumAsync(x => (decimal?)x.Amount) ?? 0;
        if (amount <= 0 || !MoneyAmount.IsWholeToman(amount) || amount > cheque.AmountToman-used || amount > invoice.Total-invoice.Cash-covered)
            return "مبلغ را به تومان صحیح و در محدوده مانده چک و فاکتور وارد کنید.";
        cheque.RowStamp = Guid.NewGuid();
        db.Add(new InvoiceChequeAllocation { CompanyId = cheque.CompanyId, ChequeId = chequeId, SaleId = sale ? id : null,
            PurchaseId = sale ? null : id, Amount = amount });
        await db.SaveChangesAsync();
        return null;
    });
}
