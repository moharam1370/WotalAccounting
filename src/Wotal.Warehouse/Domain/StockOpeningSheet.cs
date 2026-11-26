using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public sealed class StockOpeningSheet : Entity, ICompanyScoped, IFiscalYearScoped
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public long Number { get; set; }
}
