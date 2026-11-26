using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed class StockOpeningLineInput
{
    public Guid ItemId { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? UnitCostToman { get; set; }
}

public sealed record StockOpeningView(StockOpening Opening, string WarehouseName, string ItemCode,
    string ItemName, string UnitName, string? VoucherNumber = null, VoucherStatus? VoucherStatus = null, long? SheetNumber = null);

public sealed partial class StockOpeningService(IWotalDb db)
{
    public Task<List<StockOpeningView>> ListAsync(Guid companyId, Guid yearId, Guid? warehouseId = null) =>
        (from opening in db.Query<StockOpening>().AsNoTracking()
         join warehouse in db.Query<StorageWarehouse>() on opening.WarehouseId equals warehouse.Id
         join item in db.Query<StockItem>() on opening.ItemId equals item.Id
         join unit in db.Query<StockUnit>() on item.UnitId equals unit.Id
         join sheet in db.Query<StockOpeningSheet>() on opening.SheetId equals (Guid?)sheet.Id into sheets
         from sheet in sheets.DefaultIfEmpty()
         join voucher in OpeningVouchers(companyId, yearId).AsNoTracking()
             on (opening.SheetId ?? (Guid?)opening.Id) equals voucher.SourceRecordId into voucherGroup
         from voucher in voucherGroup.DefaultIfEmpty()
         where opening.CompanyId == companyId && opening.FiscalYearId == yearId &&
               (warehouseId == null || opening.WarehouseId == warehouseId)
         orderby warehouse.Name, sheet.Number, item.Name, item.Code
         select new StockOpeningView(opening, warehouse.Name, item.Code, item.Name, unit.Name,
             voucher == null ? null : voucher.Number, voucher == null ? null : voucher.Status, sheet == null ? null : sheet.Number)).ToListAsync();

    public async Task<string?> AddAsync(Guid companyId, Guid yearId, Guid warehouseId,
        DateTime? date, IReadOnlyList<StockOpeningLineInput> lines)
    {
        var year = await FindOpenYearAsync(companyId, yearId);
        if (year is null)
            return "سال مالی باز و متعلق به شرکت را انتخاب کنید.";
        if (ValidateDate(year, date) is { } dateError)
            return dateError;

        if (!await db.Query<StorageWarehouse>().AsNoTracking()
            .AnyAsync(x => x.Id == warehouseId && x.CompanyId == companyId && x.IsActive))
            return "یک انبار فعال از همین شرکت انتخاب کنید.";
        if (lines.Count == 0)
            return "حداقل یک ردیف کالا وارد کنید.";

        var itemIds = lines.Select(x => x.ItemId).Distinct().ToArray();
        if (itemIds.Contains(Guid.Empty) || itemIds.Length != lines.Count)
            return "برای هر ردیف یک کالا انتخاب کنید و کالا را در همین فرم تکرار نکنید.";
        if (lines.Any(x => ValidateAmounts(x.Quantity, x.UnitCostToman) is not null))
            return "تعداد مثبت با حداکثر ۳ رقم اعشار و بهای واحد صحیح و نامنفی به تومان وارد کنید.";

        if (await db.Query<StockIssue>().Where(x => x.CancelledAtUtc == null).AnyAsync(x => x.CompanyId == companyId && x.FiscalYearId == yearId &&
            x.WarehouseId == warehouseId && itemIds.Contains(x.ItemId) && x.Date >= date!.Value.Date))
            return "برای این کالا در این تاریخ یا بعد از آن خروج قیمت‌گذاری‌شده ثبت شده است.";
        var activeItems = await db.Query<StockItem>().AsNoTracking()
            .CountAsync(x => x.CompanyId == companyId && x.IsActive && itemIds.Contains(x.Id));
        if (activeItems != itemIds.Length)
            return "همهٔ کالاها باید فعال و متعلق به همین شرکت باشند.";

        var duplicate = await db.Query<StockOpening>().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.FiscalYearId == yearId &&
                        x.WarehouseId == warehouseId && itemIds.Contains(x.ItemId))
            .Select(x => (Guid?)x.ItemId).FirstOrDefaultAsync();
        if (duplicate is Guid existingItemId)
        {
            var code = await db.Query<StockItem>().AsNoTracking().Where(x => x.Id == existingItemId)
                .Select(x => x.Code).FirstOrDefaultAsync();
            return $"موجودی اولیهٔ کالای کد {code} در همین انبار و سال مالی ثبت شده است. ردیف قبلی را ویرایش کنید.";
        }

        var last = await db.Query<StockOpeningSheet>().IgnoreQueryFilters()
            .Where(x => x.CompanyId == companyId && x.FiscalYearId == yearId)
            .MaxAsync(x => (long?)x.Number) ?? 0;
        if (last == long.MaxValue) return "ظرفیت شماره برگه تکمیل شده است.";
        var sheet = new StockOpeningSheet { CompanyId = companyId, FiscalYearId = yearId, Number = last + 1 };
        var openings = lines.Select(line => new StockOpening
        {
            CompanyId = companyId, FiscalYearId = yearId, WarehouseId = warehouseId,
            SheetId = sheet.Id, ItemId = line.ItemId, Date = date!.Value.Date,
            Quantity = line.Quantity!.Value, UnitCostToman = line.UnitCostToman!.Value
        }).ToArray();
        if (await StageVoucherAsync(openings[0], sheet.Id, sheet.Number, openings.Sum(x => x.TotalToman)) is { } voucherError)
            return voucherError;
        db.Add(sheet);
        foreach (var opening in openings) db.Add(opening);
        return await CommitAsync("ثبت موجودی و سند انجام نشد. فهرست را تازه‌سازی و دوباره امتحان کنید.");
    }

    public async Task<string?> UpdateAsync(Guid companyId, Guid yearId, Guid openingId, Guid rowStamp,
        DateTime? date, decimal? quantity, decimal? unitCostToman)
    {
        var year = await FindOpenYearAsync(companyId, yearId);
        if (year is null)
            return "سال مالی بسته یا نامعتبر است.";
        if (ValidateDate(year, date) is { } dateError)
            return dateError;
        if (ValidateAmounts(quantity, unitCostToman) is { } amountError)
            return amountError;

        var opening = await FindAsync(companyId, yearId, openingId);
        if (opening is null || opening.RowStamp != rowStamp)
            return "ردیف در جای دیگری تغییر کرده است. فهرست را تازه‌سازی کنید.";
        if (await HasIssueAsync(opening)) return "موجودی اولیه مبنای بهای خروج ثبت‌شده است.";
        if (opening.SheetId.HasValue && date!.Value.Date != opening.Date)
            return "تاریخ برگه برای همهٔ اقلام مشترک است.";
        opening.Date = date!.Value.Date;
        opening.Quantity = quantity!.Value;
        opening.UnitCostToman = unitCostToman!.Value;
        if (await RecalculateAsync(opening, remove: false) is { } voucherError)
            return voucherError;
        db.Update(opening);
        return await CommitAsync("ویرایش موجودی اولیه و سند انجام نشد.");
    }

    public async Task<string?> RemoveAsync(Guid companyId, Guid yearId, Guid openingId, Guid rowStamp)
    {
        if (await FindOpenYearAsync(companyId, yearId) is null)
            return "سال مالی بسته یا نامعتبر است.";

        var opening = await FindAsync(companyId, yearId, openingId);
        if (opening is null || opening.RowStamp != rowStamp)
            return "ردیف در جای دیگری تغییر کرده است. فهرست را تازه‌سازی کنید.";
        if (await HasIssueAsync(opening)) return "موجودی اولیه مبنای بهای خروج ثبت‌شده است.";
        if (await RecalculateAsync(opening, remove: true) is { } voucherError)
            return voucherError;
        db.Remove(opening);
        return await CommitAsync("حذف ردیف موجودی اولیه و سند انجام نشد.");
    }

    private Task<bool> HasIssueAsync(StockOpening opening) => db.Query<StockIssue>().Where(x => x.CancelledAtUtc == null).AnyAsync(x =>
        x.CompanyId == opening.CompanyId && x.FiscalYearId == opening.FiscalYearId && x.WarehouseId == opening.WarehouseId && x.ItemId == opening.ItemId);

    public async Task<bool> HasCompanyOpeningsAsync(Guid companyId) =>
        await db.Query<StockOpening>().AnyAsync(x => x.CompanyId == companyId) ||
        await db.Query<StockReceipt>().AnyAsync(x => x.CompanyId == companyId);

    public async Task<bool> HasYearOpeningsAsync(Guid yearId) =>
        await db.Query<StockOpening>().AnyAsync(x => x.FiscalYearId == yearId) ||
        await db.Query<StockReceipt>().AnyAsync(x => x.FiscalYearId == yearId);

    public async Task<bool> HasOpeningsOutsidePeriodAsync(Guid yearId, DateTime start, DateTime end) =>
        await db.Query<StockOpening>().AnyAsync(x => x.FiscalYearId == yearId && (x.Date < start.Date || x.Date > end.Date)) ||
        await db.Query<StockReceipt>().AnyAsync(x => x.FiscalYearId == yearId && (x.Date < start.Date || x.Date > end.Date));

    private Task<FiscalYear?> FindOpenYearAsync(Guid companyId, Guid yearId) =>
        db.Query<FiscalYear>().AsNoTracking().FirstOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == yearId && !x.IsClosed);

    private Task<StockOpening?> FindAsync(Guid companyId, Guid yearId, Guid openingId) =>
        db.Query<StockOpening>().AsNoTracking().FirstOrDefaultAsync(x =>
            x.CompanyId == companyId && x.FiscalYearId == yearId && x.Id == openingId);

    private static string? ValidateDate(FiscalYear year, DateTime? date) =>
        date is DateTime value && value.Date >= year.StartDate.Date && value.Date <= year.EndDate.Date
            ? null : "تاریخ موجودی اولیه باید در محدودهٔ سال مالی باشد.";

    private static string? ValidateAmounts(decimal? quantity, decimal? cost)
    {
        if (quantity is not (> 0 and <= 999_999_999.999m) || decimal.Round(quantity.Value, 3) != quantity.Value)
            return "تعداد باید مثبت و حداکثر با سه رقم اعشار باشد.";
        if (cost is not (>= 0 and <= 999_999_999_999m) || !MoneyAmount.IsWholeToman(cost.Value))
            return "بهای واحد باید عدد صحیح نامنفی به تومان و حداکثر ۱۲ رقم باشد.";
        return null;
    }

    private async Task<string?> CommitAsync(string failure)
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return "ردیف در جای دیگری تغییر کرده است. فهرست را تازه‌سازی کنید.";
        }
        catch (DbUpdateException)
        {
            return failure;
        }
        finally { db.ResetTracking(); }
    }
}
