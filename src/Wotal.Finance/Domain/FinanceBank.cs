using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

/// <summary>فهرست مشترک بانک‌ها در تمام شرکت‌های Wotal؛ مستقل از سال مالی.</summary>
public sealed class FinanceBank : Entity, INumericCoded
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
