using Wotal.SharedKernel;

namespace Wotal.Production;

public sealed class ProductionModule : ModuleBase
{
    public override string Key => "production";
    public override string Title => "تولید";
    public override int Order => 60;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("فهرست مواد (BOM)", "bom"), Leaf("مسیر ساخت", "routings"), Leaf("ایستگاه‌ها و ماشین‌آلات", "machines")),
        Group("عملیات", Leaf("برنامه‌ریزی تولید", "planning"), Leaf("دستور تولید", "work-orders"), Leaf("ثبت مصرف مواد", "consumption"), Leaf("ثبت تولید و ضایعات", "output"), Leaf("نگهداری و تعمیرات", "maintenance")),
        Group("گزارش‌ها", Leaf("وضعیت دستورها", "order-status"), Leaf("بهره‌وری", "productivity"), Leaf("ضایعات", "scrap"), Leaf("هزینه تولید", "production-cost"))
    ];
}
