using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

public sealed class SalesInvoice : Entity, ICompanyScoped, IFiscalYearScoped
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid CustomerId { get; set; }
    public Person Customer { get; set; } = default!;
    public string Number { get; set; } = "";
    public DateTime InvoiceDate { get; set; }
    public string ServiceDescription { get; set; } = "";
    public decimal AmountToman { get; set; }
    public Guid VoucherId { get; set; }
    public AccountingVoucher Voucher { get; set; } = default!;
}
