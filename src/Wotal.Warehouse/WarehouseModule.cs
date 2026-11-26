using Wotal.SharedKernel;

namespace Wotal.Warehouse;

public sealed class WarehouseModule : ModuleBase
{
    public override IReadOnlyList<PermissionDef> Permissions => [.. base.Permissions, new("warehouse.cancel", "ابطال حواله ورود و خروج")];
    public override string Key => "warehouse";
    public override string Title => "انبار";
    public override int Order => 50;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Leaf("اطلاعات پایه", "catalog"),
        Group("عملیات", Leaf("موجودی اولیه", "opening-stock"), Leaf("حواله ورود", "receipts"), Leaf("حواله خروج", "issues"), Leaf("حواله انتقال", "transfers"), Leaf("انبارگردانی", "stocktaking"), Leaf("ارسال و حمل", "shipping")),
        Group("گزارش‌ها", Leaf("موجودی", "stock"), Leaf("کاردکس", "card"), Leaf("گردش کالا", "movements"), Leaf("سفارش‌های باز خرید", "open-purchases"))
    ];
}
