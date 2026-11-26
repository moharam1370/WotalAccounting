using Wotal.SharedKernel;

namespace Wotal.Crm;

public sealed class CrmModule : ModuleBase
{
    public override string Key => "crm";
    public override string Title => "باشگاه مشتریان";
    public override int Order => 70;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("مشتریان", "customers"), Leaf("سطوح و قوانین امتیاز", "levels")),
        Group("عملیات", Leaf("امتیاز و تخفیف", "points"), Leaf("کمپین و پیامک", "campaigns"), Leaf("پیگیری مشتری", "followups")),
        Group("گزارش‌ها", Leaf("فروش به مشتری", "sales"), Leaf("مشتریان برتر", "top-customers"), Leaf("بدهکاران", "debtors"), Leaf("اثربخشی کمپین", "campaign-report"))
    ];
}
