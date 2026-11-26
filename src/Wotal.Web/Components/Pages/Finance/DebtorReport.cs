using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Web.Components.Pages.Finance;

internal static class DebtorReport
{
    internal sealed record Row(Guid Id, string Name, decimal Cash, decimal Cheques);
    internal static bool Allowed(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true &&
        (user.IsInRole("Admin") || user.HasClaim("perm", "finance.person-debtors"));

    internal static async Task<List<Row>> Read(IWotalDb db, ICurrentContext current, CancellationToken token = default)
    {
        var lines = db.Query<AccountingVoucherLine>().Where(l => l.Voucher.CompanyId == current.CompanyId &&
            l.Voucher.FiscalYearId == current.FiscalYearId && l.Account.CompanyId == current.CompanyId);
        var cash = lines.Where(l => l.PersonId.HasValue && l.Account.Usages.Any(u =>
            u.Role == AccountUsageRole.GoodsSaleReceivable || u.Role == AccountUsageRole.ServiceSaleReceivable ||
            u.Role == AccountUsageRole.CustomerReceiptReceivable || u.Role == AccountUsageRole.ReceivedChequeCustomerBalance))
            .Select(l => new { Person = l.PersonId!.Value, Cash = l.Debit - l.Credit, Cheques = 0m });

        var notes = lines.Where(l => l.Account.Usages.Any(u => u.Role == AccountUsageRole.ReceivedChequeInHand ||
            u.Role == AccountUsageRole.ReceivedChequeSettlementClearing));
        var links = db.Query<FinanceChequeVoucher>().Where(x => x.CompanyId == current.CompanyId &&
            x.Cheque.Direction == ChequeDirection.Received);
        // System cheque entries carry the person on the cheque, manual opening entries on the line.
        var movements = from line in notes
                        join link in links on line.VoucherId equals link.VoucherId into matches
                        from link in matches.DefaultIfEmpty()
                        let person = link != null ? (Guid?)link.Cheque.PersonId : line.PersonId
                        where person.HasValue
                        select new { Person = person.Value, Cash = 0m, Cheques = line.Debit - line.Credit };
        var cashTotals = await cash.GroupBy(x => x.Person).Select(g => new { Id = g.Key, Amount = g.Sum(x => x.Cash) }).ToDictionaryAsync(x => x.Id, x => x.Amount, token);
        var chequeTotals = await movements.GroupBy(x => x.Person).Select(g => new { Id = g.Key, Amount = g.Sum(x => x.Cheques) }).ToDictionaryAsync(x => x.Id, x => x.Amount, token);
        var ids = cashTotals.Keys.Union(chequeTotals.Keys).Where(id =>
            cashTotals.GetValueOrDefault(id) > 0 || chequeTotals.GetValueOrDefault(id) > 0).ToArray();
        if (ids.Length == 0) return [];
        var names = await db.Query<Person>().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, token);
        return ids.Select(id => new Row(id, names.GetValueOrDefault(id) ?? "شخص بایگانی‌شده",
            Math.Max(0, cashTotals.GetValueOrDefault(id)), Math.Max(0, chequeTotals.GetValueOrDefault(id))))
            .OrderByDescending(r => r.Cash + r.Cheques).ThenBy(r => r.Name).ToList();
    }
}
