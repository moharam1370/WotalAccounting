namespace Wotal.Finance.Domain;

/// <summary>
/// شناسه ثابت و قابل تکرار رویداد مالی؛ مبنای حفاظت از سند تکراری.
/// فقط رویدادهای متصل به یک منشأ مشخص باید از این کلید استفاده کنند.
/// </summary>
public readonly record struct AccountingSourceKey(string Module, string Event, Guid RecordId)
{
    public const string GoodsModule = "GoodsSale";
    public const string PurchaseModule = "Purchase";
    public const string SalesInvoiceModule = "SalesInvoice";
    public const string StockOpeningModule = "StockOpening";
    public const string StockOpeningEvent = "InitialInventory";

    public static AccountingSourceKey ForSale(Guid invoiceId) =>
        new(SalesInvoiceModule, "ServiceSale", invoiceId);

    public static AccountingSourceKey ForCheque(Guid chequeId, ChequeVoucherEvent evt) =>
        evt switch
        {
            ChequeVoucherEvent.Registration => new("Cheque", "Registration", chequeId),
            ChequeVoucherEvent.Settlement => new("Cheque", "Settlement", chequeId),
            ChequeVoucherEvent.Reversal => new("Cheque", "Reversal", chequeId),
            _ => throw new ArgumentOutOfRangeException(nameof(evt), "نوع رویداد چک معتبر نیست.")
        };
}
