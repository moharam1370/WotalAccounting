using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wotal.Data;
using Wotal.Finance.Services;
using Wotal.SharedKernel;
using Wotal.Platform.Domain;

namespace Wotal.Web.Services;

public static class Seeder
{
    public static async Task RunAsync(IServiceProvider sp, IConfiguration cfg, IHostEnvironment env)
    {
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Seeder");
        try
        {
            var db = sp.GetRequiredService<WotalDbContext>();
            if (env.IsDevelopment()) await db.Database.MigrateAsync();

            var roles = sp.GetRequiredService<RoleManager<AppRole>>();
            var users = sp.GetRequiredService<UserManager<AppUser>>();
            if (!await roles.RoleExistsAsync("Admin")) await roles.CreateAsync(new AppRole { Name = "Admin" });
            if (!users.Users.Any())
            {
                var u = new AppUser { UserName = cfg["Seed:AdminUser"] ?? "admin", FullName = "مدیر سیستم" };
                var r = await users.CreateAsync(u, cfg["Seed:AdminPassword"] ?? "Admin12345");
                if (r.Succeeded) await users.AddToRoleAsync(u, "Admin");
                else log.LogError("Admin seed failed: {Errors}", string.Join(", ", r.Errors.Select(e => e.Description)));
            }

            if (!await db.Set<Company>().AnyAsync())
            {
                var c = new Company { Code = "1", Name = "شرکت اصلی" };
                db.Add(c);
                db.Add(new FiscalYear { CompanyId = c.Id, Title = "1405", StartDate = new DateTime(2026, 3, 21), EndDate = new DateTime(2027, 3, 20) });
                await db.SaveChangesAsync();
            }

            // بانک‌های پیش‌فرض: فقط برای دیتابیس تازه و بدون بانک؛ بدون بازنویسی رکوردهای موجود.
            var bankCatalog = sp.GetRequiredService<FinanceBankCatalogService>();
            await bankCatalog.EnsureInitialBanksAsync();

            // کدینگ اولیه هر شرکت، بدون نیاز به کلیک یا ثبت دستی.
            // شرکت‌هایی که هرگونه کدینگ (حتی حذف نرم) دارند، دست‌نخورده باقی می‌مانند.
            var catalog = sp.GetRequiredService<AccountCatalogService>();
            var companyIds = await db.Set<Company>().AsNoTracking()
                .Select(c => c.Id).ToListAsync();
            foreach (var companyId in companyIds)
            {
                var error = await catalog.EnsureInitialChartAsync(companyId);
                if (error is not null)
                    log.LogError("Default chart seeding failed for company {CompanyId}: {Error}",
                        companyId, error);
            }
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Seeding failed. آیا Migration ساخته و اعمال شده است؟ (README را ببینید)");
        }
    }
}
