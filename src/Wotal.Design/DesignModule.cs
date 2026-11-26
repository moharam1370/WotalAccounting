using Wotal.SharedKernel;

namespace Wotal.Design;

public sealed class DesignModule : ModuleBase
{
    public override string Key => "design";
    public override string Title => "طراحی";
    public override int Order => 80;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("دسته‌بندی طرح‌ها", "categories"), Leaf("قالب مشخصات", "templates")),
        Group("عملیات", Leaf("ثبت طرح اولیه", "drafts"), Leaf("نسخه‌ها", "revisions"), Leaf("تأیید طرح", "approvals"), Leaf("تبدیل به محصول", "to-product")),
        Group("گزارش‌ها", Leaf("وضعیت طرح‌ها", "status"), Leaf("تاریخچه نسخه‌ها", "history"))
    ];
}
