using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Finance.Services;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed partial class StockOpeningService
{
    private IQueryable<AccountingVoucher> OpeningVouchers(Guid companyId, Guid yearId) =>
        db.Query<AccountingVoucher>().Where(x => x.CompanyId == companyId && x.FiscalYearId == yearId &&
            x.SourceModule == AccountingSourceKey.StockOpeningModule &&
            x.SourceEvent == AccountingSourceKey.StockOpeningEvent);

    private async Task<string?> RecalculateAsync(StockOpening opening, bool remove)
    {
        var amount = remove ? 0 : opening.TotalToman;
        if (opening.SheetId is not Guid id)
            return await StageVoucherAsync(opening, opening.Id, null, amount);

        var sheet = await db.Query<StockOpeningSheet>().AsNoTracking().SingleAsync(x => x.Id == id);
        var siblings = await db.Query<StockOpening>().AsNoTracking()
            .Where(x => x.SheetId == id && x.Id != opening.Id).ToListAsync();
        var error = await StageVoucherAsync(opening, id, sheet.Number, amount + siblings.Sum(x => x.TotalToman));
        if (error is not null) return error;
        if (remove && siblings.Count == 0) db.Remove(sheet);
        else db.Update(sheet); // کنترل هم‌زمانی حتی وقتی جمع مبلغ برگه صفر است
        return null;
    }

    private async Task<string?> StageVoucherAsync(StockOpening opening, Guid sourceId, long? sheetNumber, decimal total)
    {
        db.ResetTracking();
        var companyId = opening.CompanyId;
        var yearId = opening.FiscalYearId;
        var voucher = await OpeningVouchers(companyId, yearId).Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.SourceRecordId == sourceId);
        if (voucher is { Status: not VoucherStatus.Draft })
        {
            db.ResetTracking();
            return "سند این موجودی اولیه قطعی است.";
        }
        if (total > 999_999_999_999_999_999m)
            return "جمع ارزش برگه باید حداکثر ۱۸ رقم باشد.";
        if (total == 0)
        {
            if (voucher is not null)
            {
                foreach (var line in voucher.Lines.ToList()) db.Remove(line);
                db.Remove(voucher);
            }
            return null;
        }
        var chart = await db.Query<AccountingAccount>().AsNoTracking()
            .Where(x => x.CompanyId == companyId).ToListAsync();
        var posting = chart.Where(x => x.IsActive && AccountCatalogService.GetLevel(x, chart) == 3).ToArray();
        var inventory = posting.Where(x => x.Usages.Any(u => u.Role == AccountUsageRole.OpeningInventory)).ToArray();
        var offset = posting.Where(x => x.Usages.Any(u => u.Role == AccountUsageRole.OpeningInventoryOffset)).ToArray();
        if (inventory.Length != 1 || offset.Length != 1 || inventory[0].Id == offset[0].Id)
            return "در کدینگ، برای هر کاربرد «موجودی اولیه · ارزش موجودی کالا» و «موجودی اولیه · تراز افتتاحیه» یک حساب معین فعال و متفاوت تعیین کنید.";

        if (voucher is null)
        {
            var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.FiscalYearId == yearId)
                .Select(x => x.Number).ToListAsync();
            var number = AccountingVoucherService.NextNumber(numbers);
            if (number.Length > 20) return "ظرفیت شماره‌گذاری سند تکمیل شده است.";
            voucher = new AccountingVoucher
            {
                CompanyId = companyId, FiscalYearId = yearId, Number = number,
                SourceModule = AccountingSourceKey.StockOpeningModule,
                SourceEvent = AccountingSourceKey.StockOpeningEvent, SourceRecordId = sourceId
            };
            db.Add(voucher);
        }
        else
        {
            foreach (var line in voucher.Lines.ToList()) db.Remove(line);
            voucher.RowStamp = Guid.NewGuid();
        }
        voucher.DocumentDate = opening.Date;
        var warehouse = await db.Query<StorageWarehouse>().Where(x => x.Id == opening.WarehouseId)
            .Select(x => x.Name).FirstOrDefaultAsync();
        voucher.Description = sheetNumber.HasValue
            ? $"موجودی اولیه · برگه {sheetNumber} · {warehouse}"
            : $"موجودی اولیه · {warehouse} · ثبت قبلی";
        db.Add(new AccountingVoucherLine { VoucherId = voucher.Id, RowNumber = 1, AccountId = inventory[0].Id, Debit = total, Description = VoucherLineDescription.FromSource(voucher, true) });
        db.Add(new AccountingVoucherLine { VoucherId = voucher.Id, RowNumber = 2, AccountId = offset[0].Id, Credit = total, Description = VoucherLineDescription.FromSource(voucher, false) });
        return null;
    }
}
