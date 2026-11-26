namespace Wotal.Finance.Domain;

public enum AccountUsageRole
{
    PurchasePendingReceipt = 1,
    PurchaseSupplierPayable = 2,
    PurchaseReceiptInventory = 3,
    PurchaseReceiptClearing = 4,
    SupplierPaymentPayable = 5,
    SupplierPaymentBank = 6,
    ReceivedChequeInHand = 7,
    ReceivedChequeCustomerBalance = 8,
    ReceivedChequeSettlementBank = 9,
    ReceivedChequeSettlementClearing = 10,
    ServiceSaleReceivable = 11,
    ServiceSaleRevenue = 12,
    IssuedChequePayable = 13,
    IssuedChequeSettlementBank = 14,
    IssuedChequeSupplierBalance = 15,
    IssuedChequeSettlementClearing = 16,
    OpeningInventory = 17,
    OpeningInventoryOffset = 18,
    GoodsSaleReceivable = 19,
    GoodsSaleRevenue = 20,
    GoodsIssueCost = 21,
    GoodsIssueInventory = 22,
    CustomerReceiptBank = 23,
    CustomerReceiptReceivable = 24,
    CashReceipt = 25,
    CashPayment = 26,
    PurchaseInputTax = 27,
    SalesOutputTax = 28,
    InternalIssueExpense = 29,
    SaleFreight = 30,
    SaleDiscount = 31
}

public sealed class AccountingAccountUsage
{
    public AccountUsageRole Role { get; init; }
}

public static class AccountUsageLabels
{
    public static string Title(this AccountUsageRole role) => role switch
    {
        AccountUsageRole.PurchasePendingReceipt => "فاکتور خرید · بهای کالا در انتظار تحویل",
        AccountUsageRole.PurchaseSupplierPayable => "فاکتور خرید · بدهی به تأمین‌کننده",
        AccountUsageRole.PurchaseReceiptInventory => "حواله ورود خرید · موجودی کالا",
        AccountUsageRole.PurchaseReceiptClearing => "حواله ورود خرید · تسویه خرید در انتظار تحویل",
        AccountUsageRole.SupplierPaymentPayable => "پرداخت به تأمین‌کننده · تسویه بدهی",
        AccountUsageRole.SupplierPaymentBank => "پرداخت به تأمین‌کننده · بانک",
        AccountUsageRole.ReceivedChequeInHand => "دریافت چک · چک دریافتی",
        AccountUsageRole.ReceivedChequeCustomerBalance => "دریافت چک · حساب مشتری",
        AccountUsageRole.ReceivedChequeSettlementBank => "وصول چک دریافتی · بانک",
        AccountUsageRole.ReceivedChequeSettlementClearing => "وصول چک دریافتی · تسویه اسناد دریافتنی",
        AccountUsageRole.ServiceSaleReceivable => "فاکتور فروش خدمات · طلب از مشتری",
        AccountUsageRole.ServiceSaleRevenue => "فاکتور فروش خدمات · درآمد خدمات",
        AccountUsageRole.IssuedChequePayable => "صدور چک پرداختی · اسناد پرداختنی",
        AccountUsageRole.IssuedChequeSettlementBank => "پاس چک پرداختی · بانک",
        AccountUsageRole.IssuedChequeSupplierBalance => "صدور چک پرداختی · حساب تأمین‌کننده",
        AccountUsageRole.IssuedChequeSettlementClearing => "پاس چک پرداختی · تسویه اسناد پرداختنی",
        AccountUsageRole.OpeningInventory => "موجودی اولیه · ارزش موجودی کالا",
        AccountUsageRole.OpeningInventoryOffset => "موجودی اولیه · تراز افتتاحیه",
        AccountUsageRole.GoodsSaleReceivable => "فاکتور فروش کالا · طلب از مشتری",
        AccountUsageRole.GoodsSaleRevenue => "فاکتور فروش کالا · درآمد فروش",
        AccountUsageRole.GoodsIssueCost => "خروج بابت فروش · بهای کالای فروش‌رفته",
        AccountUsageRole.GoodsIssueInventory => "خروج بابت فروش · موجودی کالا",
        AccountUsageRole.CustomerReceiptBank => "دریافت وجه از مشتری · بانک",
        AccountUsageRole.CustomerReceiptReceivable => "دریافت وجه از مشتری · تسویه طلب",
        AccountUsageRole.CashReceipt => "دریافت نقدی · صندوق",
        AccountUsageRole.CashPayment => "پرداخت نقدی · صندوق",
        AccountUsageRole.PurchaseInputTax => "فاکتور خرید · مالیات و عوارض خرید",
        AccountUsageRole.SalesOutputTax => "فاکتور فروش · مالیات و عوارض فروش",
        AccountUsageRole.InternalIssueExpense => "خروج مصرف داخلی · هزینه مصرف کالا",
        AccountUsageRole.SaleFreight => "فروش · کرایه دریافتی",
        AccountUsageRole.SaleDiscount => "فروش · تخفیفات فروش",
        _ => ""
    };
}
