using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.Finance.Services;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed class PurchaseInvoiceService(IWotalDb db, NumericCodeService codes, ICurrentContext current)
{
    public Task<string?> DeleteDraftAsync(Guid id, Guid stamp) => db.RunAtomicAsync(async () =>
    {
        if (!await db.Query<FiscalYear>().AnyAsync(y => y.Id == current.FiscalYearId &&
            y.CompanyId == current.CompanyId && !y.IsClosed)) return "سال مالی باید باز باشد.";
        var invoice = await db.Query<PurchaseInvoice>().Include(i => i.Lines).SingleOrDefaultAsync(i =>
            i.Id == id && i.CompanyId == current.CompanyId && i.FiscalYearId == current.FiscalYearId);
        if (invoice == null || invoice.RowStamp != stamp) return "برگه تغییر کرده است. فهرست را بازخوانی کنید.";
        if (await db.Query<InvoiceChequeAllocation>().AnyAsync(a => a.CompanyId == current.CompanyId && a.PurchaseId == id))
            return "ابتدا تخصیص‌های چک را از همین فاکتور بررسی کنید.";
        if (await db.Query<AccountingVoucher>().AnyAsync(v => v.SourceModule == "PurchaseCash" && v.SourceRecordId == id)) return "ابتدا سند تسویه نقدی مرتبط را بررسی کنید.";
        var lineIds = invoice.Lines.Select(l => l.Id).ToArray();
        if (await db.Query<StockReceipt>().AnyAsync(m => m.CancelledAtUtc == null && m.PurchaseInvoiceLineId.HasValue &&
            lineIds.Contains(m.PurchaseInvoiceLineId.Value))) return "ابتدا حواله‌های فعال این فاکتور را ابطال کنید.";
        Guid? voucherId = invoice.VoucherId;
        if (voucherId.HasValue)
        {
            var voucher = await db.Query<AccountingVoucher>().Include(v => v.Lines).SingleOrDefaultAsync(v =>
                v.Id == voucherId && v.CompanyId == current.CompanyId && v.FiscalYearId == current.FiscalYearId);
            if (voucher == null || voucher.Status != VoucherStatus.Draft || voucher.SourceRecordId != id ||
                voucher.SourceModule != AccountingSourceKey.PurchaseModule || voucher.SourceEvent != "Invoice")
                return "حذف فقط با سند پیش‌نویس متعلق به همین فاکتور ممکن است.";
            foreach (var line in voucher.Lines.ToList()) db.Remove(line);
            db.Remove(voucher);
        }
        foreach (var line in invoice.Lines.ToList()) db.Remove(line);
        db.Remove(invoice);
        await db.SaveChangesAsync();
        return null;
    });

    public Task<List<PurchaseInvoice>> ListAsync() => db.Query<PurchaseInvoice>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId)
        .Include(x => x.Supplier).Include(x => x.Voucher).Include(x => x.Lines).ThenInclude(x => x.Item)
        .OrderByDescending(x => x.CreatedAt).ToListAsync();

    public async Task<ILookup<Guid, ReceiptSummary>> ReceiptsAsync()
    {
        var people = db.Query<Person>();
        var rows = await (from receipt in db.Query<StockReceipt>().AsNoTracking()
            join line in db.Query<PurchaseInvoiceLine>() on receipt.PurchaseInvoiceLineId equals (Guid?)line.Id
            join warehouse in db.Query<StorageWarehouse>() on receipt.WarehouseId equals warehouse.Id
            where receipt.CompanyId == current.CompanyId && receipt.FiscalYearId == current.FiscalYearId
            orderby receipt.Date descending, receipt.CreatedAt descending
            select new ReceiptSummary(line.PurchaseInvoiceId, receipt.Code, receipt.Date, warehouse.Name,
                line.Item.Name, receipt.Quantity, receipt.CancelledAtUtc != null, receipt.FreightToman, receipt.Id, receipt.DriverName ?? people.Where(p => p.Id == receipt.CarrierId).Select(p => p.Name).FirstOrDefault(), receipt.FreightPaidAtUtc, receipt.FreightConfirmedBy, receipt.CreatedAt)).ToListAsync();
        return rows.ToLookup(x => x.InvoiceId);
    }

    public async Task<string?> ConfirmFreightPaidAsync(Guid receiptId)
    {
        db.ResetTracking();
        var years = db.Query<FiscalYear>();
        var receipt = await db.Query<StockReceipt>().SingleOrDefaultAsync(x => x.Id == receiptId &&
            x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId && x.CancelledAtUtc == null &&
            x.FreightToman > 0 && years.Any(y => y.Id == x.FiscalYearId && !y.IsClosed));
        if (receipt == null) return "حواله فعال با کرایه در سال مالی باز پیدا نشد.";
        if (receipt.FreightPaidAtUtc.HasValue) return null;
        receipt.FreightPaidAtUtc = DateTime.UtcNow;
        receipt.FreightConfirmedBy = current.UserName;
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateConcurrencyException) { return "وضعیت حواله تغییر کرده است. فهرست را تازه کنید."; }
        finally { db.ResetTracking(); }
    }

    public Task<List<Person>> SuppliersAsync() => db.Query<PersonCompanyRole>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId && (x.Roles & PersonRoles.Supplier) != 0)
        .Select(x => x.Person).OrderBy(x => x.Name).ToListAsync();

    public async Task<string?> SaveAsync(Guid id, Guid supplier, DateTime? date, string? code, List<StockOpeningLineInput> rows, decimal taxToman = 0, string? notes = null, decimal estimatedFreight = 0, string? driverName = null)
    {
        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year || date is null ||
            !await db.Query<FiscalYear>().AnyAsync(x => x.Id == year && x.CompanyId == company && !x.IsClosed &&
                x.StartDate <= date.Value.Date && x.EndDate >= date.Value.Date)) return "تاریخ را در سال مالی باز انتخاب کنید.";
        if (!await db.Query<PersonCompanyRole>().AnyAsync(x => x.CompanyId == company && x.PersonId == supplier &&
            (x.Roles & PersonRoles.Supplier) != 0)) return "تأمین‌کنندهٔ همین شرکت را انتخاب کنید.";
        if (rows.Count == 0 || rows.Any(x => x.Quantity is not (> 0 and <= 999999999.999m) ||
            decimal.Round(x.Quantity.Value,3) != x.Quantity || x.UnitCostToman is not (> 0 and <= 999999999999m) ||
            decimal.Truncate(x.UnitCostToman.Value) != x.UnitCostToman)) return "تعداد مثبت با حداکثر سه رقم اعشار و بهای واحد صحیح و مثبت وارد کنید.";
        if (taxToman < 0 || taxToman > 999999999999999999m || decimal.Truncate(taxToman) != taxToman)
            return "مالیات فاکتور را به تومان صحیح و نامنفی وارد کنید.";
        driverName = driverName?.Trim();
        if (estimatedFreight is < 0 or > 999999999999999999m || decimal.Truncate(estimatedFreight) != estimatedFreight || driverName?.Length > 120)
            return "کرایه را به تومان صحیح و نام راننده را حداکثر ۱۲۰ نویسه وارد کنید.";
        notes = notes?.Trim();
        if (notes?.Length > 500) return "توضیحات حداکثر ۵۰۰ نویسه است.";
        var ids = rows.Select(x => x.ItemId).Distinct().ToArray();
        if (ids.Length != rows.Count || await db.Query<StockItem>().CountAsync(x => x.CompanyId == company &&
            x.IsActive && ids.Contains(x.Id)) != ids.Length) return "هر کالا باید فعال و فقط در یک ردیف باشد.";
        var number = await codes.ResolveAsync<PurchaseInvoice>(code, scope: x => x.CompanyId == company && x.FiscalYearId == year);
        if (!number.IsValid) return number.Error;
        var invoice = new PurchaseInvoice { Id = id, CompanyId = company, FiscalYearId = year, Date = date.Value.Date,
            EstimatedFreight = estimatedFreight, DriverName = driverName, Notes = string.IsNullOrEmpty(notes) ? null : notes, TaxToman = taxToman, Code = number.Value!, SupplierId = supplier, Lines = rows.Select(x => new PurchaseInvoiceLine {
                ItemId = x.ItemId, Quantity = x.Quantity!.Value, UnitCost = x.UnitCostToman!.Value }).ToList() };
        var total = invoice.Lines.Sum(x => x.ValueOf(x.Quantity));
        if (invoice.Lines.Any(x => x.ValueOf(x.Quantity) == 0) || total + taxToman > 999999999999999999m)
            return "ارزش هر ردیف باید حداقل یک تومان و جمع فاکتور حداکثر ۱۸ رقم باشد.";
        var error = await StageVoucherAsync(company, year, invoice.Date, id, false, $"فاکتور خرید {invoice.Code}",
            total, supplier, voucher => invoice.Voucher = voucher, taxToman);
        if (error != null) return error;
        db.Add(invoice);
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateException) { return "ثبت انجام نشد. شماره و فهرست فاکتورها را بررسی کنید."; }
        finally { db.ResetTracking(); }
    }

    internal async Task<string?> StageVoucherAsync(Guid company, Guid year, DateTime date, Guid source, bool receipt,
        string description, decimal amount, Guid? supplier, Action<AccountingVoucher> assign, decimal taxToman = 0, decimal freight = 0, string? driverName = null)
    {
        var chart = await db.Query<AccountingAccount>().AsNoTracking().Where(x => x.CompanyId == company).ToListAsync();
        var posting = chart.Where(x => x.IsActive && AccountCatalogService.GetLevel(x, chart) == 3).ToList();
        var debitRole = receipt ? AccountUsageRole.PurchaseReceiptInventory : AccountUsageRole.PurchasePendingReceipt;
        var creditRole = receipt ? AccountUsageRole.PurchaseReceiptClearing : AccountUsageRole.PurchaseSupplierPayable;
        var debit = posting.Where(x => x.Usages.Any(u => u.Role == debitRole)).ToList();
        var credit = posting.Where(x => x.Usages.Any(u => u.Role == creditRole)).ToList();
        if (debit.Count != 1 || credit.Count != 1 || debit[0].Id == credit[0].Id)
            return "برای هر کاربرد بدهکار و بستانکار این عملیات خرید، یک حساب معین فعال و متفاوت تعیین کنید.";
        var numbers = await db.Query<AccountingVoucher>().IgnoreQueryFilters().Where(x => x.CompanyId == company &&
            x.FiscalYearId == year).Select(x => x.Number).ToListAsync();
        var number = AccountingVoucherService.NextNumber(numbers);
        if (number.Length > 20) return "ظرفیت شماره‌گذاری سند تکمیل شده است.";
        var voucher = new AccountingVoucher { CompanyId = company, FiscalYearId = year, Number = number, DocumentDate = date,
            Description = description, SourceModule = AccountingSourceKey.PurchaseModule, SourceRecordId = source,
            SourceEvent = receipt ? "Receipt" : "Invoice", Lines = [
                new() { RowNumber = 1, AccountId = debit[0].Id, Debit = amount + freight },
                new() { RowNumber = 2, AccountId = credit[0].Id, Credit = amount + taxToman, PersonId = supplier }
            ] };
        foreach (var line in voucher.Lines)
            line.Description = VoucherLineDescription.FromSource(voucher, line.Debit > 0);
        if (taxToman > 0)
        {
            var taxAccounts = posting.Where(x => x.Usages.Any(u => u.Role == AccountUsageRole.PurchaseInputTax)).ToList();
            if (taxAccounts.Count != 1 || taxAccounts[0].Id == debit[0].Id || taxAccounts[0].Id == credit[0].Id)
                return "در کدینگ یک معین فعال و مستقل برای کاربرد مالیات و عوارض خرید تعیین کنید.";
            voucher.Lines.Add(new AccountingVoucherLine { RowNumber = 3, AccountId = taxAccounts[0].Id,
                Debit = taxToman, Description = $"مالیات درج‌شده در {description}" });
        }
        if (freight > 0)
        {
            var payables = posting.Where(x => x.Usages.Any(u => u.Role == AccountUsageRole.PurchaseSupplierPayable)).ToList();
            if (payables.Count != 1 || payables[0].Id == debit[0].Id || payables[0].Id == credit[0].Id)
                return "برای بدهی راننده معین پرداختنی خرید را بررسی کنید.";
            if (amount == 0) voucher.Lines.Remove(voucher.Lines.Single(x => x.RowNumber == 2));
            voucher.Lines.Add(new AccountingVoucherLine { RowNumber = voucher.Lines.Count + 1,
                AccountId = payables[0].Id, Credit = freight,
                Description = $"کرایه حمل {driverName} · {description}" });
        }
        db.Add(voucher);
        assign(voucher);
        return null;
    }
}

public sealed record ReceiptSummary(Guid InvoiceId, string Code, DateTime Date, string Warehouse, string Item, decimal Quantity, bool Cancelled, decimal FreightToman, Guid Id, string? DriverName, DateTime? PaidAt, string? ConfirmedBy, DateTime CreatedAt);
