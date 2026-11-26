using Wotal.SharedKernel;

namespace Wotal.Hr;

public sealed class HrModule : ModuleBase
{
    public override string Key => "hr";
    public override string Title => "منابع انسانی";
    public override int Order => 10;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("پرسنل", "employees"), Leaf("واحد و پست سازمانی", "org"), Leaf("انواع قرارداد", "contract-types"), Leaf("تقویم کاری و شیفت", "shifts"), Leaf("انواع مرخصی", "leave-types")),
        Group("عملیات", Leaf("استخدام و قرارداد", "contracts"), Leaf("حضور و غیاب", "attendance"), Leaf("مرخصی و ماموریت", "leaves"), Leaf("اضافه‌کار", "overtime"), Leaf("آموزش", "training"), Leaf("ارزیابی", "evaluation")),
        Group("گزارش‌ها", Leaf("کارکرد", "timesheet-report"), Leaf("مانده مرخصی", "leave-balance"), Leaf("گزارش پرسنلی", "staff-report"))
    ];
}
