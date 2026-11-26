using Wotal.SharedKernel;

namespace Wotal.Finance;

public sealed class FinanceModule : ModuleBase
{
    public override string Key => "finance";
    public override string Title => "مالی و حسابداری";
    public override int Order => 20;
    public override IReadOnlyList<MenuNode> Menu =>
    [
        Group("اطلاعات پایه", Leaf("کدینگ حساب‌ها", "accounts"), Leaf("تفصیلی‌ها", "detail-accounts"), Leaf("مراکز هزینه", "cost-centers"), Leaf("بانک‌ها و صندوق‌ها", "banks")),
        Group("فروش", Leaf("فاکتور فروش", "sales-invoices")),
        Group("خرید", Leaf("درخواست خرید", "purchase-requests"), Leaf("استعلام", "rfq"), Leaf("سفارش خرید", "purchase-orders"), Leaf("فاکتور خرید", "purchase-invoices"), Leaf("مرجوعی خرید", "purchase-returns"), Leaf("ارزیابی تأمین‌کننده", "supplier-eval")),
        Group("خزانه‌داری", Leaf("دریافت و پرداخت", "payments"), Leaf("حساب‌های بانکی", "bank-accounts"), Leaf("چک‌ها", "cheques"), Leaf("تنخواه", "petty-cash"), Leaf("تطبیق بانک", "bank-recon")),
        Group("حسابداری", Leaf("اسناد حسابداری", "vouchers"), Leaf("بستن سال", "year-close"), Leaf("مالیات و ارزش افزوده", "vat")),
        Group("دارایی‌ها و هزینه", Leaf("دارایی‌های ثابت", "assets"), Leaf("بهای تمام‌شده", "costing")),
        Group("گزارش‌ها", Leaf("گزارش چک‌ها", "cheque-report"), Leaf("ریزحساب شخص", "person-debtors"), Leaf("فاکتورهای دارای مانده", "sales-purchase-report"))
    ];
}
