using Microsoft.EntityFrameworkCore;
using Wotal.SharedKernel;

namespace Wotal.Platform.Services;

// سرویس عمومی ثبت/ویرایش/حذف برای موجودیت‌های ساده؛ کد عددی با سرویس مشترک مدیریت می‌شود.
public class CrudService<T>(IWotalDb db, NumericCodeService codes) where T : Entity
{
    public Task<List<T>> ListAsync(Func<IQueryable<T>, IQueryable<T>>? shape = null)
    {
        var q = db.Query<T>().AsNoTracking();
        return (shape?.Invoke(q) ?? q).ToListAsync();
    }

    public async Task<string?> SaveAsync(T entity, bool isNew)
    {
        // فقط موجودیت‌های دارای قرارداد INumericCoded مشمول کدگذاری خودکار هستند.
        // FiscalYear.Title و UserName کد کسب‌وکاری محسوب نمی‌شوند.
        if (entity is not INumericCoded coded)
            return await Run(() => { if (isNew) db.Add(entity); else db.Update(entity); });

        var requestedCode = coded.Code;
        bool automatic = string.IsNullOrWhiteSpace(requestedCode);
        int attempts = isNew && automatic ? 3 : 1;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            var resolution = await codes.ResolveAsync<T>(automatic ? null : requestedCode,
                isNew ? null : entity.Id);
            if (!resolution.IsValid) return resolution.Error;
            coded.Code = resolution.Value!;

            try
            {
                if (isNew) db.Add(entity); else db.Update(entity);
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return "رکورد هم‌زمان تغییر کرده است؛ اطلاعات را تازه‌سازی کنید.";
            }
            catch (DbUpdateException ex)
            {
                db.ResetTracking();
                // در رقابت هم‌زمان برای کد خودکار، دوباره بزرگ‌ترین کد خوانده می‌شود.
                // قید UNIQUE دیتابیس، تضمین نهایی یکتایی کد متنی است.
                if (automatic && isNew && attempt + 1 < attempts)
                    continue;
                return DbError(ex);
            }
        }
        return "تخصیص کد خودکار انجام نشد؛ دوباره تلاش کنید.";
    }

    public Task<string?> DeleteAsync(T e) => Run(() => db.Remove(e));

    private async Task<string?> Run(Action change)
    {
        try { change(); await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return "رکورد هم‌زمان تغییر کرده است؛ اطلاعات را تازه‌سازی کنید.";
        }
        catch (DbUpdateException ex)
        {
            db.ResetTracking();
            return DbError(ex);
        }
    }

    private static string DbError(DbUpdateException ex)
    {
        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("2627", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("2601", StringComparison.OrdinalIgnoreCase)
            ? "کد یا اطلاعات یکتا تکراری است؛ مقدار دیگری وارد کنید."
            : "ذخیره انجام نشد؛ ارتباطات داده یا اطلاعات واردشده را بررسی کنید.";
    }
}
