using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Wotal.Platform.Domain;

namespace Wotal.Web.Services;

// نام کامل کاربر را به کوکی ورود اضافه می‌کند تا بدون کوئری دیتابیس نمایش داده شود
public class AppClaimsFactory(UserManager<AppUser> users, RoleManager<AppRole> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser, AppRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        id.AddClaim(new Claim("fullname", string.IsNullOrWhiteSpace(user.FullName) ? user.UserName! : user.FullName));
        return id;
    }
}
