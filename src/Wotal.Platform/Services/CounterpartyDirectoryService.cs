using Microsoft.EntityFrameworkCore;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Platform.Services;

/// <summary>
/// نمایش و مدیریت نقش مشتری/تأمین‌کننده در محدودهٔ هر شرکت.
/// اطلاعات شناسنامه‌ای فقط در Person نگهداری می‌شود و با تغییر نقش، حذف نمی‌شود.
/// هیچ ماندهٔ مالی از روی نقش تجاری محاسبه یا نگهداری نمی‌شود.
/// </summary>
public sealed class CounterpartyDirectoryService(IWotalDb db)
{
    private const PersonRoles TradingRoles = PersonRoles.Customer | PersonRoles.Supplier;

    public sealed record CounterpartyRow(
        Guid PersonId, string Code, string Name, PersonKind Kind,
        string? NationalId, string? Mobile, PersonRoles Roles);

    public sealed record PersonOption(Guid Id, string Code, string Name);

    public Task<List<Company>> CompaniesAsync() => db.Query<Company>()
        .AsNoTracking().OrderBy(x => x.Code).ToListAsync();

    public async Task<List<PersonOption>> PersonsAsync() =>
        await db.Query<Person>().AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new PersonOption(x.Id, x.Code, x.Name)).ToListAsync();

    public async Task<List<CounterpartyRow>> ListAsync(Guid companyId)
    {
        if (companyId == Guid.Empty) return [];

        // نقش‌های پرسنلی و شرکت‌های دیگر در فهرست طرف‌حساب مالی وارد نمی‌شوند.
        var links = await db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .Select(x => new { x.PersonId, x.Roles }).ToListAsync();
        var activeLinks = links.Where(x => (x.Roles & TradingRoles) != PersonRoles.None)
            .ToDictionary(x => x.PersonId, x => x.Roles);
        if (activeLinks.Count == 0) return [];

        var ids = activeLinks.Keys.ToList();
        var persons = await db.Query<Person>().AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.Name).ToListAsync();

        return persons.Select(x => new CounterpartyRow(
            x.Id, x.Code, x.Name, x.Kind,
            x.Kind == PersonKind.Legal ? x.LegalNationalId : x.NationalCode,
            x.Mobile, activeLinks[x.Id])).ToList();
    }

    public async Task<PersonRoles> TradingRolesAsync(Guid companyId, Guid personId)
    {
        var link = await db.Query<PersonCompanyRole>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.PersonId == personId);
        return (link?.Roles ?? PersonRoles.None) & TradingRoles;
    }

    /// <summary>
    /// فقط دو بیت مشتری/تأمین‌کننده تغییر می‌کند؛ نقش پرسنلی دست‌نخورده می‌ماند.
    /// در صورت نبود لینک، فقط هنگامی که حداقل یک نقش تجاری انتخاب شده باشد رکورد ساخته می‌شود.
    /// </summary>
    public async Task<string?> SaveTradingRolesAsync(
        Guid companyId, Guid personId, PersonRoles requested)
    {
        if (companyId == Guid.Empty || personId == Guid.Empty)
            return "شرکت و شخص باید انتخاب شوند.";
        if ((requested & ~TradingRoles) != PersonRoles.None)
            return "نقش انتخاب‌شده معتبر نیست.";

        if (!await db.Query<Company>().AsNoTracking().AnyAsync(x => x.Id == companyId))
            return "شرکت انتخاب‌شده وجود ندارد.";
        if (!await db.Query<Person>().AsNoTracking().AnyAsync(x => x.Id == personId))
            return "شخص انتخاب‌شده وجود ندارد.";

        try
        {
            var link = await db.Query<PersonCompanyRole>()
                .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.PersonId == personId);

            if (link is null)
            {
                if (requested == PersonRoles.None)
                    return "برای ثبت طرف‌حساب حداقل یکی از نقش‌های مشتری یا تأمین‌کننده را انتخاب کنید.";
                db.Add(new PersonCompanyRole
                {
                    CompanyId = companyId,
                    PersonId = personId,
                    Roles = requested
                });
            }
            else
            {
                // Employee و سایر بیت‌های تعریف‌شده در آینده حفظ می‌شوند.
                link.Roles = (link.Roles & ~TradingRoles) | requested;
            }

            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return "اطلاعات طرف‌حساب هم‌زمان تغییر کرده است؛ صفحه را تازه‌سازی کنید.";
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "ثبت نقش‌ها ممکن نشد؛ ممکن است این ارتباط هم‌زمان ثبت یا تغییر کرده باشد.";
        }
    }
}
