using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class StockOpening : Entity, ICompanyScoped, IFiscalYearScoped
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid? SheetId { get; set; }
    public Guid ItemId { get; set; }
    public DateTime Date { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCostToman { get; set; }

    public decimal TotalToman => Math.Round(Quantity * UnitCostToman, 0, MidpointRounding.AwayFromZero);
}
