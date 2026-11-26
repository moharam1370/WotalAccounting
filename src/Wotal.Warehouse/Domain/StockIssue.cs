using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class StockIssue : Entity, ICompanyScoped, IFiscalYearScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string? Notes { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ItemId { get; set; }
    public DateTime Date { get; set; }
    public string Code { get; set; } = "";
    public Guid? GoodsSaleLineId { get; set; }
    public Guid? RecipientId { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }
    public string Recipient { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal CostToman { get; set; }
}
