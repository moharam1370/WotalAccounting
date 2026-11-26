using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Finance.Services;
using Wotal.SharedKernel;

namespace Wotal.Warehouse.Services;

internal static class GoodsPosting
{
    internal static async Task<(Guid? Id, string? Error)> StageAsync(IWotalDb db, Guid company, Guid year,
        Guid source, DateTime date, string evt, string description, decimal value,
        AccountUsageRole debit, AccountUsageRole credit, Guid? person = null, decimal tax = 0, decimal services = 0, decimal freight = 0, decimal discount = 0)
    {
        var chart = await db.Query<AccountingAccount>().AsNoTracking().Where(x => x.CompanyId == company).ToListAsync();
        var posting = chart.Where(x => x.IsActive && AccountCatalogService.GetLevel(x, chart) == 3).ToList();
        var lines = new List<AccountingVoucherLine>();
        string? Add(AccountUsageRole role, decimal dr, decimal cr, Guid? detail = null)
        {
            var matches = posting.Where(x => x.Usages.Any(u => u.Role == role)).ToList();
            if (matches.Count != 1 || lines.Any(l => l.AccountId == matches[0].Id))
                return $"در کدینگ برای «{role.Title()}» یک معین فعال و مستقل تعیین کنید.";
            lines.Add(new AccountingVoucherLine { RowNumber = lines.Count + 1, AccountId = matches[0].Id,
                PersonId = detail, Debit = dr, Credit = cr, Description = $"{role.Title()} · {description}" });
            return null;
        }
        var error = Add(debit, value + tax + freight - discount, 0, person);
        if (error == null && (services == 0 || value > services)) error = Add(credit, 0, value - services);
        if (error == null && services > 0)
        {
            var serviceAccounts = posting.Where(x => x.Usages.Any(u => u.Role == AccountUsageRole.ServiceSaleRevenue)).ToList();
            var goodsCredit = lines.FirstOrDefault(x => x.Credit > 0);
            if (serviceAccounts.Count == 1 && goodsCredit != null && goodsCredit.AccountId == serviceAccounts[0].Id)
                goodsCredit.Credit += services;
            else
                error = Add(AccountUsageRole.ServiceSaleRevenue, 0, services);
        }
        if (error == null && freight > 0) error = Add(AccountUsageRole.SaleFreight, 0, freight);
        if (error == null && discount > 0) error = Add(AccountUsageRole.SaleDiscount, discount, 0);
        if (error == null && tax > 0) error = Add(AccountUsageRole.SalesOutputTax, 0, tax);
        if (error != null) return (null,error);
        var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().Where(x => x.CompanyId == company &&
            x.FiscalYearId == year).Select(x => x.Number).ToListAsync();
        var voucher = new AccountingVoucher { CompanyId = company, FiscalYearId = year, DocumentDate = date.Date,
            Number = AccountingVoucherService.NextNumber(numbers), Description = description, SourceModule = AccountingSourceKey.GoodsModule,
            SourceEvent = evt, SourceRecordId = source, Lines = lines };
        if (voucher.Number.Length > 20) return (null,"ظرفیت شماره سند تکمیل شده است.");
        db.Add(voucher);
        return (voucher.Id,null);
    }
}
