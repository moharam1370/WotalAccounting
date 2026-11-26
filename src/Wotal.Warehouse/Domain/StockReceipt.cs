using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class StockReceipt : Entity, ICompanyScoped, IFiscalYearScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string? Notes { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid? PurchaseInvoiceLineId { get; set; }
    public PurchaseInvoiceLine? PurchaseInvoiceLine { get; set; }
    public decimal FreightToman { get; set; }
    public string? DriverName { get; set; }
    public DateTime? FreightPaidAtUtc { get; set; }
    public string? FreightConfirmedBy { get; set; }
    public Guid? CarrierId { get; set; }
    public Guid ItemId { get; set; }
    public DateTime Date { get; set; }
    public decimal Quantity { get; set; }
    public const int CancellationReasonMaxLength = 300;

    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }
    public string Code { get; set; } = "";
}
