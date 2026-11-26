using Wotal.SharedKernel;

namespace Wotal.Web.Services;

public class CurrentContext : ICurrentContext
{
    public Guid? CompanyId { get; set; }
    public Guid? FiscalYearId { get; set; }
    public string? UserName { get; set; }
}
