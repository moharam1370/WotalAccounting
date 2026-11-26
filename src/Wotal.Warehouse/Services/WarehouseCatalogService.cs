using Microsoft.EntityFrameworkCore;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed class WarehouseCatalogService(IWotalDb db, NumericCodeService codes)
{
    public Task<List<T>> ListAsync<T>(Guid companyId) where T : Entity, IWarehouseDefinition =>
        db.Query<T>().AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code.Length).ThenBy(x => x.Code).ToListAsync();

    public async Task<string?> SaveAsync<T>(Guid companyId, T input, bool isNew)
        where T : Entity, IWarehouseDefinition
    {
        if (input.CompanyId != companyId ||
            !await db.Query<Company>().AsNoTracking().AnyAsync(x => x.Id == companyId))
            return "شرکت انتخاب‌شده معتبر نیست.";

        var name = input.Name.Trim();
        if (name.Length is 0 or > 200)
            return "نام را با حداکثر ۲۰۰ کاراکتر وارد کنید.";

        T? original = null;
        if (!isNew)
        {
            original = await db.Query<T>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == input.Id && x.CompanyId == companyId);
            if (original is null)
                return "این مورد در شرکت انتخاب‌شده پیدا نشد.";
            if (original.RowStamp != input.RowStamp)
                return "اطلاعات در جای دیگری تغییر کرده‌اند. فهرست را تازه‌سازی کنید.";
        }

        if (input is StockItem item)
        {
            var previous = original as StockItem;
            var previousCategory = previous?.CategoryId;
            var previousUnit = previous?.UnitId;
            if (!await db.Query<ItemCategory>().AsNoTracking().AnyAsync(x =>
                x.Id == item.CategoryId && x.CompanyId == companyId && (x.IsActive || x.Id == previousCategory)))
                return "یک دسته‌بندی فعال از همین شرکت انتخاب کنید.";
            if (!await db.Query<StockUnit>().AsNoTracking().AnyAsync(x =>
                x.Id == item.UnitId && x.CompanyId == companyId && (x.IsActive || x.Id == previousUnit)))
                return "یک واحد شمارش فعال از همین شرکت انتخاب کنید.";
        }

        var requestedCode = input.Code;
        var automatic = string.IsNullOrWhiteSpace(requestedCode);
        var attempts = automatic ? 3 : 1;
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var resolution = await codes.ResolveAsync<T>(requestedCode, isNew ? null : input.Id,
                x => x.CompanyId == companyId);
            if (resolution.Error is not null)
                return resolution.Error;

            var code = resolution.Value!.TrimStart('0');
            if (code.Length == 0)
                return "کد باید بزرگ‌تر از صفر باشد.";

            input.Name = name;
            input.Code = code;
            try
            {
                if (isNew)
                    db.Add(input);
                else
                    db.Update(input);
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                input.Code = requestedCode;
                return "اطلاعات در جای دیگری تغییر کرده‌اند. فهرست را تازه‌سازی کنید.";
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                input.Code = requestedCode;
                var duplicate = await db.Query<T>().IgnoreQueryFilters().AsNoTracking()
                    .AnyAsync(x => x.CompanyId == companyId && x.Code == code && x.Id != input.Id);
                if (!duplicate)
                    return "ذخیره انجام نشد. اطلاعات و ارتباط‌های رکورد را بررسی کنید.";
                if (!automatic)
                    return "این کد در همین شرکت قبلاً ثبت شده است.";
            }
        }

        return "تخصیص کد خودکار انجام نشد. دوباره تلاش کنید.";
    }
}
