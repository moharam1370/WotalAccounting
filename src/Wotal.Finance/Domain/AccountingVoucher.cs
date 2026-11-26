using Wotal.SharedKernel;

namespace Wotal.Finance.Domain;

public enum VoucherStatus
{
    Draft = 1,
    Posted = 2
}

/// <summary>سرآیند سند حسابداری؛ شماره در محدوده شرکت و سال مالی یکتا است.</summary>
public sealed class AccountingVoucher : Entity, ICompanyScoped, IFiscalYearScoped
{
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string Number { get; set; } = "";
    public DateTime DocumentDate { get; set; }
    public string? Description { get; set; }
    // منشأِ رویداد مالی، اختیاری برای سندهای دستی و الزامی برای رویدادهای سامانه‌ای.
    // یکتایی این سه فیلد، همراه CompanyId، در پایگاه داده اعمال می‌شود.
    public string? SourceModule { get; set; }
    public string? SourceEvent { get; set; }
    public Guid? SourceRecordId { get; set; }
    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;
    public DateTime? PostedAtUtc { get; set; }
    public ICollection<AccountingVoucherLine> Lines { get; set; } = new List<AccountingVoucherLine>();
}

/// <summary>ردیف سند؛ تفصیلی شخص اختیاری است و به Person مشترک اشاره می‌کند.</summary>
public sealed class AccountingVoucherLine : Entity
{
    public Guid VoucherId { get; set; }
    public AccountingVoucher Voucher { get; set; } = null!;
    public int RowNumber { get; set; }
    public Guid AccountId { get; set; }
    public AccountingAccount Account { get; set; } = null!;
    public Guid? PersonId { get; set; }
    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}
