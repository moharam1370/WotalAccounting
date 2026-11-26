using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class PurchaseInvoice : Entity, ICompanyScoped, IFiscalYearScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string Code { get; set; } = "";
    public DateTime Date { get; set; }
    public string? Notes { get; set; }
    public decimal EstimatedFreight { get; set; }
    public string? DriverName { get; set; }
    public decimal TaxToman { get; set; }
    public decimal PayableToman => Lines.Sum(x => x.ValueOf(x.Quantity)) + TaxToman;
    public Guid SupplierId { get; set; }
    public Person Supplier { get; set; } = null!;
    public Guid VoucherId { get; set; }
    public AccountingVoucher Voucher { get; set; } = null!;
    public List<PurchaseInvoiceLine> Lines { get; set; } = [];
}

public sealed class PurchaseInvoiceLine : Entity
{
    public Guid PurchaseInvoiceId { get; set; }
    public Guid ItemId { get; set; }
    public StockItem Item { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Received { get; set; }
    public decimal ValueOf(decimal quantity) => decimal.Round(quantity * UnitCost, 0, MidpointRounding.AwayFromZero);
}
