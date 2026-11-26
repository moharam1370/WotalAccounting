using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wotal.Data;
using Wotal.Platform.Domain;

namespace Wotal.Web.Services;

public sealed record WorkspaceOption(Guid CompanyId, Guid YearId, string Company, string Year, bool IsClosed)
{
    public string Url => $"/work/{CompanyId:N}/{YearId:N}/";
}

public sealed class WorkspaceAccess(WotalDbContext db, UserManager<AppUser> users, IUserClaimsPrincipalFactory<AppUser> claimsFactory)
{
    public const string YearClaim = "wotal:fiscal-year";

    public async Task<List<WorkspaceOption>> ListAsync(ClaimsPrincipal principal,
        Guid? companyId = null, Guid? yearId = null)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive)
            return [];

        var years = db.Set<FiscalYear>().AsNoTracking()
            .Where(x => (companyId == null || x.CompanyId == companyId) && (yearId == null || x.Id == yearId));
        if (!await users.IsInRoleAsync(user, "Admin"))
        {
            var granted = (await users.GetClaimsAsync(user))
                .Where(x => x.Type == YearClaim).Select(x => Guid.TryParse(x.Value, out var id) ? id : Guid.Empty)
                .Where(x => x != Guid.Empty).ToArray();
            years = years.Where(x => granted.Contains(x.Id));
        }

        return await Options(years).ToListAsync();
    }

    public async Task<bool> IsCurrentAsync(ClaimsPrincipal principal)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return false;
        var fresh = await claimsFactory.CreateAsync(user);
        var originalIdentity = (ClaimsIdentity)principal.Identity!;
        var currentIdentity = (ClaimsIdentity)fresh.Identity!;
        return ClaimValues(principal, originalIdentity.RoleClaimType)
                   .SetEquals(ClaimValues(fresh, currentIdentity.RoleClaimType)) &&
               ClaimValues(principal, "perm").SetEquals(ClaimValues(fresh, "perm")) &&
               fresh.FindFirstValue("AspNet.Identity.SecurityStamp") == principal.FindFirstValue("AspNet.Identity.SecurityStamp");
    }

    private static HashSet<string> ClaimValues(ClaimsPrincipal principal, string type) =>
        principal.FindAll(type).Select(x => x.Value).ToHashSet(StringComparer.Ordinal);

    public Task<List<WorkspaceOption>> AllAsync() => Options(db.Set<FiscalYear>().AsNoTracking()).ToListAsync();

    private IQueryable<WorkspaceOption> Options(IQueryable<FiscalYear> years) =>
        from year in years
        join company in db.Set<Company>().AsNoTracking() on year.CompanyId equals company.Id
        orderby company.Name, year.StartDate descending
        select new WorkspaceOption(company.Id, year.Id, company.Name, year.Title, year.IsClosed);

    public static bool TryParsePath(PathString path, out Guid company, out Guid year, out PathString prefix, out PathString rest)
    {
        company = year = Guid.Empty;
        prefix = rest = default;
        if (!path.StartsWithSegments("/work", out var value) || value.Value is not { } relative)
            return false;

        var parts = relative.Split('/', 4);
        if (parts.Length < 3 || !Guid.TryParseExact(parts[1], "N", out company) ||
            !Guid.TryParseExact(parts[2], "N", out year))
            return false;

        prefix = new PathString($"/work/{parts[1]}/{parts[2]}");
        rest = new PathString(parts.Length == 4 ? "/" + parts[3] : "/");
        return true;
    }
}
