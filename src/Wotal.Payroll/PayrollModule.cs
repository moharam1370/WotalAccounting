using Wotal.SharedKernel;

namespace Wotal.Payroll;

public sealed class PayrollModule : ModuleBase
{
    public override string Key => "payroll";
    public override string Title => "حقوق و دستمزد";
    public override int Order => 40;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("فرمول و ضرایب", "formulas"), Leaf("جدول مالیات و بیمه", "tax-insurance"), Leaf("انواع مزایا و کسورات", "items")),
        Group("عملیات", Leaf("محاسبه حقوق ماهانه", "monthly"), Leaf("وام و مساعده", "loans"), Leaf("پاداش و عیدی و سنوات", "bonuses"), Leaf("لیست بیمه و مالیات", "insurance-tax-lists"), Leaf("پرداخت بانکی", "bank-payment")),
        Group("گزارش‌ها", Leaf("فیش حقوقی", "payslip"), Leaf("لیست حقوق", "payroll-list"), Leaf("هزینه حقوق برای حسابداری", "payroll-cost"))
    ];
}
