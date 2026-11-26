using Wotal.Finance.Domain;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class GoodsSale : Entity, ICompanyScoped, IFiscalYearScoped, INumericCoded
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string Code { get; set; } = "";
    public DateTime Date { get; set; }
    public string? Notes { get; set; }
    public Guid? VoucherId { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public bool Formal { get; set; }

    public decimal TaxToman { get; set; }
    public Guid? CatalogServiceId { get; set; }
    public string? ServiceTitle { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal Freight { get; set; }
    public decimal Discount { get; set; }
    public decimal PayableToman => CalculateTotal(Lines.Sum(x => x.ValueOf(x.Quantity)), ServiceFee, Freight, Discount, TaxToman);
    public static decimal CalculateTotal(decimal goods, decimal service, decimal freight, decimal discount, decimal tax)
        => goods + service + freight - discount + tax;
    public Guid CustomerId { get; set; }
    public Person Customer { get; set; } = null!;
    public List<GoodsSaleLine> Lines { get; set; } = [];
}

public sealed class GoodsSaleLine : Entity
{
    public Guid GoodsSaleId { get; set; }
    public Guid? ItemId { get; set; }
    public StockItem? Item { get; set; }
    public string? ServiceDescription { get; set; }
    public string DisplayName => ServiceDescription ?? Item?.Name ?? "";
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }

    public decimal ValueOf(decimal quantity) => decimal.Round(quantity * UnitCost, 0, MidpointRounding.AwayFromZero);
}

public sealed class SaleCatalogService : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public string Title { get; set; } = "";
    public decimal Fee { get; set; }
}
