using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Wotal.Finance.Domain;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Web.Components.Pages.Finance;

internal sealed class InvoiceReportQuery(IWotalDb db, ICurrentContext current)
{
    internal sealed class Row
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = "";
        public string Person { get; init; } = "";
        public DateTime CreatedAt { get; init; }
        public DateTime Date { get; init; }
        public decimal Total { get; init; }
        public decimal Pending { get; init; }
        public decimal Paid { get; init; }
        public decimal Cash { get; init; }
        public decimal Remaining => Total - Paid - Cash;
        public decimal Uncovered => Math.Max(0, Remaining - Pending);
    }

    internal static bool CanReadReport(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
        && (user.IsInRole("Admin") || user.HasClaim("perm", "finance.sales-purchase-report"));

    internal static async Task<(bool Sale, bool Purchase)> Access(IAuthorizationService auth, ClaimsPrincipal user)
        => ((await auth.AuthorizeAsync(user, "finance.sales-invoices")).Succeeded,
            (await auth.AuthorizeAsync(user, "finance.purchase-invoices")).Succeeded);

    private IQueryable<GoodsSale> Sales => db.Query<GoodsSale>().Where(s =>
        s.CompanyId == current.CompanyId && s.FiscalYearId == current.FiscalYearId);

    internal Task<int> Quotes() => Sales.CountAsync(s => s.VoucherId == null);

    internal IQueryable<Row> Open(bool sale)
    {
        var allocations = db.Query<InvoiceChequeAllocation>().Where(a => a.CompanyId == current.CompanyId);
        var cleared = allocations.Where(a => a.Cheque.Status == ChequeStatus.Collected || a.Cheque.Status == ChequeStatus.Cleared);
        var pending = allocations.Where(a => a.Cheque.Status == ChequeStatus.Received ||
            a.Cheque.Status == ChequeStatus.Deposited || a.Cheque.Status == ChequeStatus.Issued);
        var cash = db.Query<AccountingVoucherLine>().Where(l => l.Voucher.CompanyId == current.CompanyId && l.Voucher.FiscalYearId == current.FiscalYearId);
        var rows = sale ? Sales.Where(s => s.VoucherId != null).Select(s => new Row {
            Id = s.Id, Code = s.Code, CreatedAt = s.CreatedAt, Date = s.InvoiceDate ?? s.Date, Person = s.Customer.Name,
            Total = s.Lines.Sum(l => Math.Round(l.Quantity * l.UnitCost, 0)) + s.ServiceFee + s.Freight - s.Discount + s.TaxToman,
            Cash = cash.Where(l => l.RowNumber == 1 && l.Voucher.SourceModule == "SaleCash" && l.Voucher.SourceRecordId == s.Id).Sum(l => (decimal?)l.Debit) ?? 0,
            Paid = cleared.Where(a => a.SaleId == s.Id).Sum(a => (decimal?)a.Amount) ?? 0,
            Pending = pending.Where(a => a.SaleId == s.Id).Sum(a => (decimal?)a.Amount) ?? 0
        }) : db.Query<PurchaseInvoice>().Where(p => p.CompanyId == current.CompanyId &&
            p.FiscalYearId == current.FiscalYearId).Select(p => new Row {
            Id = p.Id, Code = p.Code, CreatedAt = p.CreatedAt, Date = p.Date, Person = p.Supplier.Name,
            Total = p.Lines.Sum(l => Math.Round(l.Quantity * l.UnitCost, 0)) + p.TaxToman,
            Cash = cash.Where(l => l.RowNumber == 1 && l.Voucher.SourceModule == "PurchaseCash" && l.Voucher.SourceRecordId == p.Id).Sum(l => (decimal?)l.Debit) ?? 0,
            Paid = cleared.Where(a => a.PurchaseId == p.Id).Sum(a => (decimal?)a.Amount) ?? 0,
            Pending = pending.Where(a => a.PurchaseId == p.Id).Sum(a => (decimal?)a.Amount) ?? 0
        });
        return rows.Where(r => r.Total > r.Paid + r.Cash);
    }
}
