using Microsoft.AspNetCore.Identity;

namespace Wotal.Web.Services;

/// <summary>پیام‌های خطای Identity برای تمام عملیات کاربران و گذرواژه‌ها.</summary>
public sealed class PersianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(nameof(DefaultError), "عملیات انجام نشد. لطفاً دوباره تلاش کنید.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "اطلاعات هم‌زمان تغییر کرده است. صفحه را تازه‌سازی و دوباره تلاش کنید.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "رمز عبور فعلی اشتباه است.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "کد تأیید نامعتبر است.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "این روش ورود قبلاً به حساب دیگری متصل شده است.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), $"نام کاربری «{userName}» معتبر نیست.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), $"ایمیل «{email}» معتبر نیست.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"نام کاربری «{userName}» قبلاً ثبت شده است.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), $"ایمیل «{email}» قبلاً ثبت شده است.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), $"نام نقش «{role}» معتبر نیست.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), $"نقش «{role}» قبلاً ثبت شده است.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "این کاربر از قبل رمز عبور دارد.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "قفل شدن حساب برای این کاربر فعال نیست.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), $"کاربر قبلاً عضو نقش «{role}» است.");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), $"کاربر عضو نقش «{role}» نیست.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"رمز عبور باید حداقل {length} کاراکتر داشته باشد.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"رمز عبور باید حداقل {uniqueChars} کاراکتر متفاوت داشته باشد.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "رمز عبور باید حداقل یک نماد مانند ! یا @ داشته باشد.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "رمز عبور باید حداقل یک عدد داشته باشد.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "رمز عبور باید حداقل یک حرف کوچک انگلیسی داشته باشد.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "رمز عبور باید حداقل یک حرف بزرگ انگلیسی داشته باشد.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
