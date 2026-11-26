using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Web.Components.Pages.Finance;

internal sealed class PersonActivity(IWotalDb db, ICurrentContext current)
{
    private IQueryable<AccountingVoucherLine> Lines => db.Query<AccountingVoucherLine>().Where(l =>
        l.Voucher.CompanyId == current.CompanyId && l.Voucher.FiscalYearId == current.FiscalYearId &&
        l.Account.CompanyId == current.CompanyId);
    private IQueryable<FinanceChequeVoucher> Links => db.Query<FinanceChequeVoucher>().Where(x =>
        x.CompanyId == current.CompanyId && x.Cheque.CompanyId == current.CompanyId &&
        x.Cheque.Direction == ChequeDirection.Received && x.Voucher.FiscalYearId == current.FiscalYearId);
    private IQueryable<AccountingVoucherLine> Notes => Lines.Where(l => l.Account.Usages.Any(u =>
        u.Role == AccountUsageRole.ReceivedChequeInHand || u.Role == AccountUsageRole.ReceivedChequeSettlementClearing));

    internal sealed record Note(Guid Id, Guid PersonId, string Name, string Number, string Bank,
        DateTime Due, decimal Face, decimal Open, ChequeStatus Status);
    internal async Task<List<Note>> OpenNotes(CancellationToken token = default)
    {
        var open = from l in Notes join k in Links on l.VoucherId equals k.VoucherId
                   group l by k.ChequeId into g
                   where g.Sum(l => l.Debit - l.Credit) > 0
                   select new { Id = g.Key, Amount = g.Sum(l => l.Debit - l.Credit) };
        return await (from c in db.Query<FinanceCheque>() join o in open on c.Id equals o.Id
                      orderby c.DueDate, c.ChequeNumber
                      select new Note(c.Id,c.PersonId,c.Person.Name,c.ChequeNumber,c.BankName,c.DueDate,
                          c.AmountToman,o.Amount,c.Status)).ToListAsync(token);
    }

    internal sealed record Row(DateTime Date,DateTime CreatedAt,string Voucher,string Description,string Source,string? Link,
        decimal Purchase,decimal Payment,decimal Change,decimal Balance,string Status);

    internal async Task<List<Row>> Statement(Guid person)
    {
        var trade = Lines.Where(l => l.PersonId == person && l.Account.Usages.Any(u =>
            u.Role == AccountUsageRole.GoodsSaleReceivable || u.Role == AccountUsageRole.ServiceSaleReceivable ||
            u.Role == AccountUsageRole.PurchaseSupplierPayable || u.Role == AccountUsageRole.SupplierPaymentPayable ||
            u.Role == AccountUsageRole.CustomerReceiptReceivable || u.Role == AccountUsageRole.ReceivedChequeCustomerBalance));
        var ids = Links.Where(k => k.Cheque.PersonId == person).Select(k => k.VoucherId);
        var notes = Notes.Where(l => ids.Contains(l.VoucherId) ||
            (l.PersonId == person && !Links.Any(k => k.VoucherId == l.VoucherId)));
        var moves = await trade.Concat(notes).Select(l => new { l.Id,l.VoucherId,l.Voucher.Number,l.Voucher.DocumentDate,
            l.Voucher.SourceModule,l.Voucher.CreatedAt,l.Voucher.Status,l.Description,l.Debit,l.Credit }).Distinct().ToListAsync();
        var sales = await db.Query<GoodsSale>().Where(s => s.CompanyId == current.CompanyId && s.FiscalYearId == current.FiscalYearId &&
            s.CustomerId == person && s.VoucherId.HasValue).ToDictionaryAsync(s => s.VoucherId!.Value);
        var services = await db.Query<SalesInvoice>().Where(s => s.CompanyId == current.CompanyId && s.FiscalYearId == current.FiscalYearId &&
            s.CustomerId == person).ToDictionaryAsync(s => s.VoucherId);
        var cheques = await Links.Where(k => k.Cheque.PersonId == person).Select(k => new { k.VoucherId,k.Event,k.ChequeId,
            k.Cheque.ChequeNumber }).ToDictionaryAsync(k => k.VoucherId);
        var bankReceipts = (await Lines.Where(l => l.Debit > 0 && l.Account.Usages.Any(u =>
            u.Role == AccountUsageRole.CustomerReceiptBank || u.Role == AccountUsageRole.CashReceipt) &&
            trade.Any(t => t.VoucherId == l.VoucherId && t.Credit > 0)).Select(l => l.VoucherId).Distinct().ToListAsync()).ToHashSet();
        decimal balance = 0;
        var result = new List<Row>();
        foreach (var g in moves.OrderBy(x => x.DocumentDate).ThenBy(x => x.CreatedAt).ThenBy(x => x.VoucherId).GroupBy(x => x.VoucherId))
        {
            var first = g.First();
            decimal change = g.Sum(x => x.Debit - x.Credit), purchase = 0, payment = 0;
            string source = "سند " + first.Number;
            string? link = null;
            if (sales.TryGetValue(g.Key,out var sale))
            {
                source = "فاکتور فروش " + sale.Code;
                link = $"m/finance/sales-invoices?source={sale.Id}";
                purchase = change;
            }
            else if (services.TryGetValue(g.Key,out var service))
            {
                source = "فاکتور خدمات " + service.Number;
                purchase = change;
            }
            else if (cheques.TryGetValue(g.Key,out var cheque))
            {
                source = (cheque.Event switch { ChequeVoucherEvent.Registration => "دریافت چک ", ChequeVoucherEvent.Settlement => "وصول چک ", _ => "اصلاح چک " }) + cheque.ChequeNumber;
                link = $"m/finance/cheques?source={cheque.ChequeId}";
                if (cheque.Event == ChequeVoucherEvent.Settlement) payment = -change;
            }
            else if (bankReceipts.Contains(g.Key)) { source = "دریافت وجه · سند " + first.Number; payment = Math.Max(0,-change); }
            if (first.SourceModule == "PurchaseCash") source = "پرداخت به تأمین‌کننده · سند " + first.Number;
            balance += change;
            result.Add(new(first.DocumentDate,first.CreatedAt,first.Number,string.Join(" / ",g.Select(x=>x.Description).Distinct()),source,link,
                purchase,payment,change,balance,first.Status == VoucherStatus.Posted ? "قطعی" : "پیش‌نویس"));
        }
        return result;
    }
}
