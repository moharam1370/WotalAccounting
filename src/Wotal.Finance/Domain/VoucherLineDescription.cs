namespace Wotal.Finance.Domain;

public static class VoucherLineDescription
{
    public static string? FromSource(AccountingVoucher voucher, bool debit)
    {
        var caption = (voucher.SourceModule, voucher.SourceEvent) switch
        {
            (AccountingSourceKey.PurchaseModule, "Invoice") => debit ? "بهای خرید در انتظار تحویل" : "ثبت بدهی به تأمین‌کننده",
            (AccountingSourceKey.PurchaseModule, "Receipt") => debit ? "افزایش موجودی بابت کالای تحویل‌شده" : "انتقال بهای کالای تحویلی از خرید در انتظار تحویل",
            (AccountingSourceKey.StockOpeningModule, AccountingSourceKey.StockOpeningEvent) => debit ? "ثبت ارزش موجودی ابتدای دوره" : "ثبت طرف حساب افتتاحیهٔ انبار",
            _ => null
        };
        return caption == null ? null : string.IsNullOrWhiteSpace(voucher.Description) ? caption : $"{caption} · {voucher.Description}";
    }
}
