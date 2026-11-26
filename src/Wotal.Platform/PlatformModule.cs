using Wotal.SharedKernel;

namespace Wotal.Platform;

public sealed class PlatformModule : ModuleBase
{
    public override string Key => "platform";
    public override string Title => "تنظیمات سیستم";
    public override int Order => 100;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("مدیریت", Leaf("کاربران", "users"), Leaf("نقش‌ها", "roles"), Leaf("شرکت‌ها", "companies"), Leaf("سال‌های مالی", "fiscal-years"), Leaf("اشخاص", "persons")),
        Group("سیستم", Leaf("تنظیمات", "settings"), Leaf("لاگ فعالیت‌ها", "audit-log"))
    ];
}
