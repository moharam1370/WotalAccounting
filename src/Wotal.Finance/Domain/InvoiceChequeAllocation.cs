using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

public sealed class InvoiceChequeAllocation : Entity, ICompanyScoped
{
    public Guid CompanyId { get; set; }
    public Guid ChequeId { get; set; }
    public FinanceCheque Cheque { get; set; } = null!;
    public Guid? SaleId { get; set; }
    public Guid? PurchaseId { get; set; }
    public decimal Amount { get; set; }
}
