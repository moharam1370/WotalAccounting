using System.Globalization;
using System.Linq.Expressions;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Wotal.SharedKernel;

namespace Wotal.Platform.Services;

public sealed record NumericCodeResult(string? Value, string? Error)
{
    public bool IsValid => Error is null;
}

/// <summary>
/// تخصیص کد در لایهٔ برنامه با EF Core؛ بدون Trigger، Stored Procedure یا SQL خام.
/// کدها رشته هستند تا صفرهای ابتدای کد دستی از بین نروند.
/// برای یکتایی، معادل عددی کدهای 0001 و 1 یکسان محسوب می‌شود.
/// </summary>
public sealed class NumericCodeService(IWotalDb db)
{
    private const int MaxCodeDigits = 20; // مطابق محدودیت فعلی ستون Code

    /// <param name="scope">در ماژول‌های آینده می‌توان دامنهٔ کد را به شرکت/سال مالی محدود کرد.</param>
    public async Task<NumericCodeResult> ResolveAsync<T>(
        string? requested, Guid? currentId = null,
        Expression<Func<T, bool>>? scope = null,
        CancellationToken cancellationToken = default)
        where T : Entity
    {
        if (!typeof(INumericCoded).IsAssignableFrom(typeof(T)))
            throw new InvalidOperationException("این موجودیت از کد عددی پشتیبانی نمی‌کند.");

        string code = Persian.ToEnglish(requested ?? string.Empty).Trim();
        bool automatic = code.Length == 0;

        if (!automatic && (code.Length > MaxCodeDigits || !IsAsciiDigits(code)))
            return new(null, "کد باید فقط شامل اعداد باشد و حداکثر ۲۰ رقم داشته باشد.");

        var query = db.Query<T>().IgnoreQueryFilters().AsNoTracking();
        if (scope is not null) query = query.Where(scope);

        BigInteger maximum = BigInteger.Zero;
        BigInteger? requestedNumber = automatic
            ? null : BigInteger.Parse(code, CultureInfo.InvariantCulture);

        // فقط شناسه و کد خوانده می‌شود؛ هیچ SQL سفارشی اجرا نمی‌شود.
        // خواندن رکوردهای حذف نرم نیز مانع استفادهٔ دوباره از کد قبلی است.
        await foreach (var entry in query
            .Select(e => new { e.Id, Code = EF.Property<string>(e, nameof(INumericCoded.Code)) })
            .AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            string oldCode = Persian.ToEnglish(entry.Code ?? string.Empty).Trim();
            if (!IsAsciiDigits(oldCode)) continue; // داده‌های قدیمی غیراستاندارد

            var value = BigInteger.Parse(oldCode, CultureInfo.InvariantCulture);
            if (value > maximum) maximum = value;
            if (!automatic && entry.Id != currentId && value == requestedNumber)
                return new(null, "این کد قبلاً ثبت شده است. کد دیگری وارد کنید.");
        }

        if (automatic)
        {
            code = (maximum + BigInteger.One).ToString(CultureInfo.InvariantCulture);
            if (code.Length > MaxCodeDigits)
                return new(null, "ظرفیت کدهای عددی این بخش تکمیل شده است.");
        }
        return new(code, null);
    }

    private static bool IsAsciiDigits(string value) =>
        value.Length > 0 && value.All(c => c is >= '0' and <= '9');
}
