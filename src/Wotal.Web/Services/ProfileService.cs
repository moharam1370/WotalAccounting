using Microsoft.AspNetCore.Identity;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Web.Services;

public class ProfileService(UserManager<AppUser> users) : IProfileService
{
    public async Task<string?> ChangePasswordAsync(string userName, string currentPassword, string newPassword)
    {
        var u = await users.FindByNameAsync(userName);
        if (u is null) return "کاربر پیدا نشد.";
        var r = await users.ChangePasswordAsync(u, currentPassword, newPassword);
        return r.Succeeded ? null
            : string.Join("، ", r.Errors.Select(e => e.Code == "PasswordMismatch" ? "رمز فعلی اشتباه است." : e.Description));
    }
}
