namespace Wotal.SharedKernel;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public Guid RowStamp { get; set; } = Guid.NewGuid();

    public Entity ShallowCopy() => (Entity)MemberwiseClone();
}

public interface ICompanyScoped { Guid CompanyId { get; set; } }
public interface IFiscalYearScoped { Guid FiscalYearId { get; set; } }

// موجودیت‌هایی که کد کسب‌وکاری عددی و یکتا دارند این قرارداد را پیاده می‌کنند.
// دامنهٔ یکتایی از نوع موجودیت (و در آینده با فیلتر شرکت/سال مالی) مشخص می‌شود.
public interface INumericCoded
{
    string Code { get; set; }
}
