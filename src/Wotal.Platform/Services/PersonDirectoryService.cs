using Microsoft.EntityFrameworkCore;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Platform.Services;

public sealed record PersonDirectoryRow(Person Person, string CompanyRoles);

/// <summary>
/// بانک اشخاص در سطح Wotal مشترک است، اما نقش‌های تجاری با کلید (CompanyId, PersonId) جدا هستند.
/// مجوز مشاهده اسناد مالی از نقش تجاری استخراج نمی‌شود.
/// </summary>
public sealed class PersonDirectoryService(IWotalDb db, NumericCodeService codes)
{
    private static readonly PersonRoles AllowedRoles =
        PersonRoles.Customer | PersonRoles.Supplier | PersonRoles.Employee;

    public Task<List<Company>> CompaniesAsync() =>
        db.Query<Company>().AsNoTracking().OrderBy(c => c.Code).ToListAsync();

    public async Task<List<PersonDirectoryRow>> ListAsync()
    {
        var persons = await db.Query<Person>().AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var companies = (await CompaniesAsync()).ToDictionary(c => c.Id, c => c.Name);
        var links = await db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.Roles != PersonRoles.None).ToListAsync();

        var byPerson = links.GroupBy(x => x.PersonId).ToDictionary(
            g => g.Key,
            g => string.Join(" | ", g.Where(x => companies.ContainsKey(x.CompanyId))
                .OrderBy(x => companies[x.CompanyId])
                .Select(x => companies[x.CompanyId] + ": " + RolesTitle(x.Roles))));

        return persons.Select(p => new PersonDirectoryRow(p,
            byPerson.TryGetValue(p.Id, out var title) ? title : "—")).ToList();
    }

    public async Task<Dictionary<Guid, PersonRoles>> CompanyRolesAsync(Guid personId) =>
        await db.Query<PersonCompanyRole>().AsNoTracking()
            .Where(x => x.PersonId == personId)
            .ToDictionaryAsync(x => x.CompanyId, x => x.Roles);

    public async Task<string?> SaveAsync(Person input, bool isNew,
        IReadOnlyDictionary<Guid, PersonRoles> companyRoles)
    {
        var originalCode = input.Code;
        bool automatic = string.IsNullOrWhiteSpace(originalCode);
        var name = (input.Name ?? "").Trim();
        if (name.Length is 0 or > 200) return "نام شخص الزامی است و حداکثر ۲۰۰ کاراکتر دارد.";
        if (input.Kind is not (PersonKind.Natural or PersonKind.Legal))
            return "نوع شخص معتبر نیست.";

        var nationalCode = CleanNumber(input.NationalCode);
        var legalId = CleanNumber(input.LegalNationalId);
        var mobile = CleanNumber(input.Mobile);
        var phone = CleanNumber(input.Phone);
        var registration = Clean(input.RegistrationNumber);
        var email = Clean(input.Email);
        var address = Clean(input.Address);

        if (input.Kind == PersonKind.Natural)
        {
            legalId = null;
            registration = null;
            if (nationalCode is not null && !HasDigits(nationalCode, 10))
                return "کد ملی شخص حقیقی باید ۱۰ رقم باشد.";
        }
        else
        {
            nationalCode = null;
            if (legalId is not null && !HasDigits(legalId, 11))
                return "شناسه ملی شخص حقوقی باید ۱۱ رقم باشد.";
        }
        if (mobile?.Length > 20 || phone?.Length > 30 || registration?.Length > 40 ||
            email?.Length > 200 || address?.Length > 1000)
            return "طول یکی از اطلاعات تماس یا ثبتی بیشتر از حد مجاز است.";
        if (companyRoles.Any(x => (x.Value & ~AllowedRoles) != PersonRoles.None))
            return "نقش تجاری نامعتبر است.";

        var ids = await db.Query<Company>().AsNoTracking().Select(x => x.Id).ToListAsync();
        if (companyRoles.Keys.Any(id => !ids.Contains(id)))
            return "یکی از شرکت‌های انتخاب‌شده وجود ندارد.";

        var id = input.Id;
        if (nationalCode is not null && await db.Query<Person>()
                .AnyAsync(x => x.Id != id && x.NationalCode == nationalCode))
            return "کد ملی قبلاً برای شخص دیگری ثبت شده است.";
        if (legalId is not null && await db.Query<Person>()
                .AnyAsync(x => x.Id != id && x.LegalNationalId == legalId))
            return "شناسه ملی قبلاً برای شخص حقوقی دیگری ثبت شده است.";

        // کد خودکار در لحظهٔ ذخیره تعیین می‌شود، نه هنگام بازشدن فرم.
        // با رقابت هم‌زمان، پس از خطای ثبت برای کد خودکار تا سه بار تلاش می‌کنیم.
        int maxAttempts = isNew && automatic ? 3 : 1;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            var codeResult = await codes.ResolveAsync<Person>(automatic ? null : originalCode,
                isNew ? null : id);
            if (!codeResult.IsValid) return codeResult.Error;
            input.Code = codeResult.Value!;

            try
            {
                Person person;
                if (isNew)
                {
                    person = input;
                    db.Add(person);
                }
                else
                {
                    person = await db.Query<Person>().FirstOrDefaultAsync(x => x.Id == id)
                        ?? throw new InvalidOperationException("شخص موردنظر پیدا نشد.");
                }

                person.Code = input.Code;
                person.Name = name;
                person.Kind = input.Kind;
                person.NationalCode = nationalCode;
                person.LegalNationalId = legalId;
                person.RegistrationNumber = registration;
                person.Mobile = mobile;
                person.Phone = phone;
                person.Email = email;
                person.Address = address;

                var existing = await db.Query<PersonCompanyRole>()
                    .Where(x => x.PersonId == person.Id).ToListAsync();
                foreach (var link in existing)
                    link.Roles = companyRoles.GetValueOrDefault(link.CompanyId, PersonRoles.None);

                foreach (var (companyId, roles) in companyRoles)
                {
                    if (roles == PersonRoles.None || existing.Any(x => x.CompanyId == companyId))
                        continue;
                    db.Add(new PersonCompanyRole
                    {
                        PersonId = person.Id, CompanyId = companyId, Roles = roles
                    });
                }

                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ResetTracking();
                return "اطلاعات هم‌زمان توسط کاربر دیگری تغییر کرده است؛ صفحه را تازه‌سازی کنید.";
            }
            catch (DbUpdateException)
            {
                db.ResetTracking();
                if (automatic && isNew && attempt + 1 < maxAttempts)
                    continue;
                return "ثبت انجام نشد؛ کد یا شناسه تکراری است یا ارتباط داده‌ها معتبر نیست.";
            }
            catch (InvalidOperationException ex)
            {
                db.ResetTracking();
                return ex.Message;
            }
        }
        return "تخصیص کد خودکار انجام نشد؛ دوباره تلاش کنید.";
    }

    public async Task<string?> DeleteAsync(Guid personId)
    {
        if (await db.Query<AppUser>().AnyAsync(u => u.PersonId == personId))
            return "این شخص به یک حساب کاربری متصل است و ابتدا باید ارتباط کاربر حذف شود.";
        if (await db.Query<PersonChannelLink>().AnyAsync(x => x.PersonId == personId))
            return "این شخص به یک پیام‌رسان متصل است و ابتدا باید آن ارتباط قطع شود.";

        try
        {
            var person = await db.Query<Person>().FirstOrDefaultAsync(p => p.Id == personId);
            if (person is null) return "شخص موردنظر پیدا نشد.";
            foreach (var link in await db.Query<PersonCompanyRole>()
                         .Where(x => x.PersonId == personId).ToListAsync())
                db.Remove(link);
            db.Remove(person);
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "حذف امکان‌پذیر نیست؛ این شخص در اطلاعات دیگر استفاده شده است.";
        }
    }

    public static string RolesTitle(PersonRoles roles)
    {
        var titles = new List<string>();
        if (roles.HasFlag(PersonRoles.Customer)) titles.Add("مشتری");
        if (roles.HasFlag(PersonRoles.Supplier)) titles.Add("تأمین‌کننده");
        if (roles.HasFlag(PersonRoles.Employee)) titles.Add("پرسنل");
        return titles.Count == 0 ? "بدون نقش" : string.Join("، ", titles);
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static string? CleanNumber(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : Persian.ToEnglish(s.Trim());
    private static bool HasDigits(string s, int length) =>
        s.Length == length && s.All(c => c is >= '0' and <= '9');
}
