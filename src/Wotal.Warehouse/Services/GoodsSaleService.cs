using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Finance.Services;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed class SaleLineInput
{
    public bool IsService { get; set; }
    public Guid ItemId { get; set; }
    public string? Description { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? UnitCostToman { get; set; }
}

public sealed record ServiceSaleHistoryRow(Guid Id, string Number, DateTime InvoiceDate, DateTime CreatedAt,
    Person Customer, string ServiceDescription, decimal AmountToman, Guid VoucherId, string VoucherNumber, VoucherStatus Status);

public sealed class GoodsSaleService(IWotalDb db, NumericCodeService codes, ICurrentContext current)
{
    private static bool IsAmount(decimal value) => value >= 0 && value <= 999999999999999999m && decimal.Truncate(value) == value;

    public Task<string?> DeleteDraftAsync(Guid id, Guid stamp) => db.RunAtomicAsync(async () =>
    {
        if (!await db.Query<FiscalYear>().AnyAsync(y => y.Id == current.FiscalYearId &&
            y.CompanyId == current.CompanyId && !y.IsClosed)) return "سال مالی باید باز باشد.";
        var invoice = await db.Query<GoodsSale>().Include(i => i.Lines).SingleOrDefaultAsync(i =>
            i.Id == id && i.CompanyId == current.CompanyId && i.FiscalYearId == current.FiscalYearId);
        if (invoice == null || invoice.RowStamp != stamp) return "برگه تغییر کرده است. فهرست را بازخوانی کنید.";
        if (await db.Query<InvoiceChequeAllocation>().AnyAsync(a => a.CompanyId == current.CompanyId && a.SaleId == id))
            return "ابتدا تخصیص‌های چک را از همین فاکتور بررسی کنید.";
        if (await db.Query<AccountingVoucher>().AnyAsync(v => v.SourceModule == "SaleCash" && v.SourceRecordId == id)) return "ابتدا سند تسویه نقدی مرتبط را بررسی کنید.";
        var lineIds = invoice.Lines.Select(l => l.Id).ToArray();
        if (await db.Query<StockIssue>().AnyAsync(m => m.CancelledAtUtc == null && m.GoodsSaleLineId.HasValue &&
            lineIds.Contains(m.GoodsSaleLineId.Value))) return "ابتدا حواله‌های فعال این فاکتور را ابطال کنید.";
        Guid? voucherId = invoice.VoucherId;
        if (voucherId.HasValue)
        {
            var voucher = await db.Query<AccountingVoucher>().Include(v => v.Lines).SingleOrDefaultAsync(v =>
                v.Id == voucherId && v.CompanyId == current.CompanyId && v.FiscalYearId == current.FiscalYearId);
            if (voucher == null || voucher.Status != VoucherStatus.Draft || voucher.SourceRecordId != id ||
                voucher.SourceModule != AccountingSourceKey.GoodsModule || voucher.SourceEvent != "Invoice")
                return "حذف فقط با سند پیش‌نویس متعلق به همین فاکتور ممکن است.";
            foreach (var line in voucher.Lines.ToList()) db.Remove(line);
            db.Remove(voucher);
        }
        foreach (var line in invoice.Lines.ToList()) db.Remove(line);
        db.Remove(invoice);
        await db.SaveChangesAsync();
        return null;
    });

    public Task<List<SaleCatalogService>> CatalogAsync() => db.Query<SaleCatalogService>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId).OrderBy(x => x.Title).ToListAsync();

    public async Task<string?> DefineServiceAsync(string? title, decimal? fee, Guid? id = null, Guid? stamp = null)
    {
        title = title?.Trim();
        if (current.CompanyId is not Guid company || string.IsNullOrEmpty(title) || title.Length > 150 ||
            !fee.HasValue || fee.Value <= 0 || !IsAmount(fee.Value)) return "عنوان و تعرفهٔ صحیح و مثبت را وارد کنید.";
        if (id.HasValue)
        {
            var row = await db.Query<SaleCatalogService>().SingleOrDefaultAsync(x => x.CompanyId == company && x.Id == id);
            if (row == null || row.RowStamp != stamp) return "خدمت تغییر کرده یا حذف شده است. دوباره انتخاب کنید.";
            row.Title = title;
            row.Fee = fee.Value;
        }
        else db.Add(new SaleCatalogService { CompanyId = company, Title = title, Fee = fee.Value });
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateException) { return "ثبت نشد. عنوان تکراری یا خطای ذخیره‌سازی را بررسی کنید."; }
        finally { db.ResetTracking(); }
    }

    public async Task<string?> DeleteServiceAsync(Guid id, Guid stamp)
    {
        var row = await db.Query<SaleCatalogService>().SingleOrDefaultAsync(x => x.CompanyId == current.CompanyId && x.Id == id);
        if (row == null) return null;
        if (row.RowStamp != stamp) return "خدمت تغییر کرده است. دوباره انتخاب کنید.";
        db.Remove(row);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateException) { return "حذف انجام نشد. فهرست خدمات را بررسی کنید."; }
        finally { db.ResetTracking(); }
    }

    public Task<List<ServiceSaleHistoryRow>> ServiceHistoryAsync() =>
        (from sale in db.Query<GoodsSale>().AsNoTracking()
         join voucher in db.Query<AccountingVoucher>().AsNoTracking() on sale.VoucherId equals (Guid?)voucher.Id
         where sale.CompanyId == current.CompanyId && sale.FiscalYearId == current.FiscalYearId
             && voucher.CompanyId == sale.CompanyId && voucher.FiscalYearId == sale.FiscalYearId
             && sale.CatalogServiceId.HasValue
         orderby sale.InvoiceDate descending, voucher.CreatedAt descending, sale.Id descending
         select new ServiceSaleHistoryRow(sale.Id, sale.Code, sale.InvoiceDate ?? sale.Date, voucher.CreatedAt,
             sale.Customer, sale.ServiceTitle ?? "", sale.ServiceFee, voucher.Id, voucher.Number, voucher.Status))
        .ToListAsync();

    public Task<List<GoodsSale>> ListAsync() => db.Query<GoodsSale>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId)
        .Include(x => x.Customer).Include(x => x.Lines).ThenInclude(x => x.Item)
        .OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).ToListAsync();
    public Task<string?> ConvertAsync(Guid id, DateTime date) => db.RunAtomicAsync(async () =>
    {
        db.ResetTracking();
        var sale = await db.Query<GoodsSale>().Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id &&
            x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId);
        if (sale == null) return "پیش‌فاکتور پیدا نشد.";
        if (sale.VoucherId.HasValue) return null;
        if (date.Date < sale.Date || !await db.Query<FiscalYear>().AnyAsync(x => x.Id == sale.FiscalYearId &&
            x.CompanyId == sale.CompanyId && !x.IsClosed && x.StartDate <= date.Date && x.EndDate >= date.Date))
            return "تاریخ صدور باید از تاریخ پیش‌فاکتور به بعد و در سال مالی باز باشد.";
        foreach (var group in sale.Lines.Where(l => l.ItemId.HasValue).GroupBy(l => l.ItemId!.Value))
        {
            var item = group.Key;
            var opened = await db.Query<StockOpening>().Where(x => x.CompanyId == sale.CompanyId &&
                x.FiscalYearId == sale.FiscalYearId && x.ItemId == item && x.Date <= date.Date).SumAsync(x => x.Quantity);
            var received = await db.Query<StockReceipt>().Where(x => x.CompanyId == sale.CompanyId &&
                x.FiscalYearId == sale.FiscalYearId && x.ItemId == item && x.CancelledAtUtc == null && x.Date <= date.Date).SumAsync(x => x.Quantity);
            var issues = db.Query<StockIssue>().Where(x => x.CompanyId == sale.CompanyId &&
                x.FiscalYearId == sale.FiscalYearId && x.ItemId == item && x.CancelledAtUtc == null);
            var issued = await issues.Where(x => x.Date <= date.Date).SumAsync(x => x.Quantity);
            var soldLines = db.Query<GoodsSale>().Where(x => x.CompanyId == sale.CompanyId &&
                x.FiscalYearId == sale.FiscalYearId && x.VoucherId != null).SelectMany(x => x.Lines).Where(l => l.ItemId == item);
            var promised = await soldLines.SumAsync(l => l.Quantity);
            var delivered = await issues.Where(x => x.Date <= date.Date && soldLines.Any(l => l.Id == x.GoodsSaleLineId)).SumAsync(x => x.Quantity);
            var available = opened + received - issued - (promised - delivered);
            if (group.Sum(l => l.Quantity) > available)
            {
                var name = await db.Query<StockItem>().Where(i => i.Id == item).Select(i => i.Name).SingleAsync();
                return $"موجودی آزاد «{name}» برای صدور کافی نیست. قابل فروش: {Persian.Digits(Math.Max(0m, available).ToString("#,##0.###"))}";
            }
        }
        var services = sale.ServiceFee + sale.Lines.Where(x => x.ItemId == null).Sum(x => x.ValueOf(x.Quantity));
        var receivable = sale.Lines.All(x => x.ItemId == null)
            ? AccountUsageRole.ServiceSaleReceivable : AccountUsageRole.GoodsSaleReceivable;
        var result = await GoodsPosting.StageAsync(db, sale.CompanyId, sale.FiscalYearId, sale.Id, date, "Invoice",
            $"فاکتور فروش {sale.Code}", sale.PayableToman - sale.TaxToman - sale.Freight + sale.Discount, receivable,
            AccountUsageRole.GoodsSaleRevenue, sale.CustomerId, sale.TaxToman, services, sale.Freight, sale.Discount);
        if (result.Error != null) return result.Error;
        sale.VoucherId = result.Id;
        sale.InvoiceDate = date.Date;
        await db.SaveChangesAsync();
        return null;
    });

    public Task<string?> SaveAsync(Guid id, Guid customer, DateTime? date, string? code, List<StockOpeningLineInput> rows, decimal taxToman = 0, string? notes = null, bool formal = false)
        => SaveQuoteAsync(id, customer, date, code, rows.Select(x => new SaleLineInput {
            ItemId = x.ItemId, Quantity = x.Quantity, UnitCostToman = x.UnitCostToman }).ToList(), taxToman, notes, formal);

    public async Task<string?> SaveQuoteAsync(Guid id, Guid customer, DateTime? date, string? code,
        List<SaleLineInput> rows, decimal taxToman, string? notes, bool formal,
        Guid? serviceId = null, decimal freight = 0, decimal discount = 0, decimal? serviceFee = null)
    {
        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year || date is null ||
            !await db.Query<FiscalYear>().AnyAsync(x => x.Id == year && x.CompanyId == company && !x.IsClosed &&
                x.StartDate <= date.Value.Date && x.EndDate >= date.Value.Date)) return "تاریخ را در سال مالی باز انتخاب کنید.";
        if (!await db.Query<PersonCompanyRole>().AnyAsync(x => x.CompanyId == company && x.PersonId == customer &&
            (x.Roles & PersonRoles.Customer) != 0)) return "مشتریٔ همین شرکت را انتخاب کنید.";
        if (!formal) taxToman = 0;
        if (!IsAmount(freight) || !IsAmount(discount)) return "کرایه و تخفیف باید مبلغ صحیح و نامنفی باشند.";
        var selected = serviceId.HasValue ? await db.Query<SaleCatalogService>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == serviceId && x.CompanyId == company) : null;
        if (serviceId.HasValue && selected == null) return "خدمت انتخاب‌شده در فهرست این شرکت موجود نیست.";
        if (serviceFee.HasValue && (selected == null || !IsAmount(serviceFee.Value)))
            return "برای خدمت انتخاب‌شده مبلغ صحیح و نامنفی وارد کنید.";
        if (rows.Count == 0 && selected == null) return "حداقل یک کالا یا یک خدمت انتخاب کنید.";
        if (rows.Any(x => x.Quantity is not (> 0 and <= 999999999.999m) ||
            decimal.Round(x.Quantity.Value,3) != x.Quantity || x.UnitCostToman is not (> 0 and <= 999999999999m) ||
            decimal.Truncate(x.UnitCostToman.Value) != x.UnitCostToman)) return "تعداد مثبت با حداکثر سه رقم اعشار و بهای واحد صحیح و مثبت وارد کنید.";
        if (taxToman < 0 || taxToman > 999999999999999999m || decimal.Truncate(taxToman) != taxToman)
            return "مالیات فاکتور را به تومان صحیح و نامنفی وارد کنید.";
        notes = notes?.Trim();
        if (notes?.Length > 500) return "توضیحات حداکثر ۵۰۰ نویسه است.";
        if (rows.Any(x => x.IsService && (string.IsNullOrWhiteSpace(x.Description) || x.Description.Trim().Length > 300)))
            return "شرح هر خدمت را در حداکثر ۳۰۰ نویسه وارد کنید.";
        var goods = rows.Where(x => !x.IsService).ToList();
        var ids = goods.Select(x => x.ItemId).Distinct().ToArray();
        if (ids.Length != goods.Count || ids.Length > 0 && await db.Query<StockItem>().CountAsync(x => x.CompanyId == company &&
            x.IsActive && ids.Contains(x.Id)) != ids.Length) return "هر کالا باید فعال و فقط در یک ردیف باشد.";
        var number = await codes.ResolveAsync<GoodsSale>(code, scope: x => x.CompanyId == company && x.FiscalYearId == year);
        if (!number.IsValid) return number.Error;
        var invoice = new GoodsSale { Id = id, CompanyId = company, FiscalYearId = year, Date = date.Value.Date,
            CatalogServiceId = selected?.Id, ServiceTitle = selected?.Title, ServiceFee = serviceFee ?? selected?.Fee ?? 0,
            Freight = freight, Discount = discount, Formal = formal, Notes = string.IsNullOrEmpty(notes) ? null : notes, TaxToman = taxToman, Code = number.Value!, CustomerId = customer, Lines = rows.Select(x => new GoodsSaleLine {
                ItemId = x.IsService ? null : x.ItemId, ServiceDescription = x.IsService ? x.Description!.Trim() : null, Quantity = x.Quantity!.Value, UnitCost = x.UnitCostToman!.Value }).ToList() };
        var total = invoice.Lines.Sum(x => x.ValueOf(x.Quantity));
        if (discount > total + invoice.ServiceFee || invoice.PayableToman <= 0) return "تخفیف از جمع کالا و خدمت بیشتر است یا مبلغ قابل پرداخت مثبت نیست.";
        if (invoice.Lines.Any(x => x.ValueOf(x.Quantity) == 0) || total + invoice.ServiceFee + freight + taxToman > 999999999999999999m)
            return "ارزش هر ردیف باید حداقل یک تومان و جمع فاکتور حداکثر ۱۸ رقم باشد.";
        db.Add(invoice);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateException) { return "ثبت انجام نشد. شماره و فهرست فاکتورها را بررسی کنید."; }
        finally { db.ResetTracking(); }
    }

}
