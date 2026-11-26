using Wotal.SharedKernel;

namespace Wotal.Quality;

public sealed class QualityModule : ModuleBase
{
    public override string Key => "quality";
    public override string Title => "کنترل کیفیت";
    public override int Order => 30;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("چک‌لیست‌ها و استانداردها", "checklists"), Leaf("انواع عیب", "defect-types"), Leaf("ابزار اندازه‌گیری", "instruments")),
        Group("عملیات", Leaf("بازرسی ورودی", "incoming"), Leaf("بازرسی حین تولید", "in-process"), Leaf("بازرسی نهایی", "final"), Leaf("عدم انطباق (NCR)", "ncr"), Leaf("اقدام اصلاحی", "capa"), Leaf("کالیبراسیون", "calibration")),
        Group("گزارش‌ها", Leaf("نرخ عیب", "defect-rate"), Leaf("نمودار پارتو", "pareto"), Leaf("کیفیت تأمین‌کنندگان", "supplier-quality"))
    ];
}
