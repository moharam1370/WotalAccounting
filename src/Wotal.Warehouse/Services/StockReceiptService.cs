using Microsoft.EntityFrameworkCore;
using Wotal.Platform.Domain;
using Wotal.Finance.Domain;
using Wotal.Platform.Services;
using Wotal.SharedKernel;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Services;

public sealed record StockMovement(Guid WarehouseId, Guid ItemId, DateTime Date, string Code,
    decimal Quantity, bool Opening, Guid Id, DateTime? CancelledAtUtc, string? CancellationReason, string? InvoiceCode = null, DateTime CreatedAt = default, decimal CostToman = 0, string? Recipient = null, string? Notes = null);

public sealed class StockReceiptService(IWotalDb db, NumericCodeService codes, ICurrentContext current)
{
    public async Task<string?> SaveAsync(Guid requestId, Guid warehouse, Guid item, DateTime? date, decimal? quantity, string? code)
    {
        return await SaveAsync(requestId, warehouse, item, date, quantity, code, null);
    }

    public async Task<string?> SaveAsync(Guid requestId, Guid warehouse, Guid item, DateTime? date, decimal? quantity,
        string? code, Guid? purchaseLine, string? notes = null) =>
        await SaveLineAsync(requestId, warehouse, item, date, quantity, code, purchaseLine, 0, null, notes);

    private async Task<string?> SaveLineAsync(Guid requestId, Guid warehouse, Guid item, DateTime? date, decimal? quantity,
        string? code, Guid? purchaseLine, decimal freight, string? carrier, string? notes)
    {
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (notes?.Length > 500) return "توضیحات حواله حداکثر ۵۰۰ نویسه است.";
        db.ResetTracking();
        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year ||
            date is null || !await db.Query<FiscalYear>().AnyAsync(x => x.CompanyId == company &&
                x.Id == year && !x.IsClosed && x.StartDate <= date.Value.Date && x.EndDate >= date.Value.Date))
            return "تاریخ حواله باید در سال مالی بازِ همین شرکت باشد.";
        if (quantity is not decimal qty || qty <= 0 || qty > 999999999.999m || decimal.Round(qty, 3) != qty)
            return "مقدار مثبت با حداکثر سه رقم اعشار وارد کنید.";
        if (!await db.Query<StorageWarehouse>().AnyAsync(x => x.Id == warehouse && x.CompanyId == company && x.IsActive) ||
            !await db.Query<StockItem>().AnyAsync(x => x.Id == item && x.CompanyId == company && x.IsActive))
            return "انبار و کالای فعال را انتخاب کنید.";
        var existing = await db.Query<StockReceipt>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId);
        if (existing is not null)
            return existing.CancelledAtUtc is null && existing.WarehouseId == warehouse && existing.ItemId == item && existing.Date == date.Value.Date &&
                existing.CompanyId == company && existing.FiscalYearId == year && existing.FreightToman == freight && existing.DriverName == carrier && existing.Notes == notes && existing.Quantity == qty && existing.PurchaseInvoiceLineId == purchaseLine ? null : "حواله قبلاً ثبت شده است.";
        if (await db.Query<StockIssue>().Where(x => x.CancelledAtUtc == null).AnyAsync(x => x.CompanyId == company && x.FiscalYearId == year &&
            x.WarehouseId == warehouse && x.ItemId == item && x.Date > date.Value.Date))
            return "تاریخ ورود قبل از خروج قیمت‌گذاری‌شده است.";
        var number = await codes.ResolveAsync<StockReceipt>(code, scope: x => x.CompanyId == company && x.FiscalYearId == year);
        if (!number.IsValid) return number.Error;
        if (purchaseLine is Guid lineId)
        {
            var invoice = await db.Query<PurchaseInvoice>().Where(x => x.CompanyId == company && x.FiscalYearId == year)
                .Include(x => x.Lines).SingleOrDefaultAsync(x => x.Lines.Any(l => l.Id == lineId));
            var line = invoice?.Lines.Single(l => l.Id == lineId);
            if (invoice == null || line == null || line.ItemId != item || qty > line.Quantity - line.Received ||
                date.Value.Date < invoice.Date) return "تاریخ، کالا یا تعداد با ماندهٔ فاکتور خرید سازگار نیست.";
            var amount = line.ValueOf(line.Received + qty) - line.ValueOf(line.Received);
            if (amount > 0 || freight > 0)
            {
                var posting = new PurchaseInvoiceService(db, codes, current);
                var error = await posting.StageVoucherAsync(company, year, date.Value.Date, requestId, true,
                    $"حواله ورود {number.Value} · فاکتور خرید {invoice.Code}", amount, null, _ => { }, freight: freight, driverName: carrier);
                if (error != null) return error;
            }
            line.Received += qty;
        }
        db.Add(new StockReceipt { Id = requestId, CompanyId = company, FiscalYearId = year, WarehouseId = warehouse,
            Notes = notes, FreightToman = freight, DriverName = carrier, PurchaseInvoiceLineId = purchaseLine, ItemId = item, Date = date.Value.Date, Quantity = qty, Code = number.Value! });
        try { await db.SaveChangesAsync(); return null; }
        catch (DbUpdateException) { db.ResetTracking(); return "ذخیره انجام نشد. شماره حواله و وضعیت اتصال را بررسی کنید و دوباره تلاش کنید."; }
    }


    public async Task<string?> ReceiveInvoiceAsync(Guid invoiceId, Guid warehouse, DateTime? date,
        IReadOnlyList<InvoiceDeliveryQuantity> rows, decimal freight = 0, string? carrier = null, string? notes = null)
    {
        if (freight < 0 || freight > 999999999999999999m || decimal.Truncate(freight) != freight)
            return "کرایه را به تومان و به صورت عدد صحیح مثبت وارد کنید.";
        carrier = carrier?.Trim();
        if (carrier?.Length > 120) return "نام راننده حداکثر ۱۲۰ نویسه است."; 
        if (rows.Count == 0 || rows.Any(x => x.Quantity <= 0 || x.Quantity > 999999999.999m) ||
            rows.Select(x => x.LineId).Distinct().Count() != rows.Count)
            return "مقدار تحویل حداقل یک قلم را وارد کنید.";
        var lines = await db.Query<PurchaseInvoice>().AsNoTracking()
            .Where(x => x.Id == invoiceId && x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId)
            .SelectMany(x => x.Lines).ToDictionaryAsync(x => x.Id);
        if (rows.Any(x => !lines.ContainsKey(x.LineId))) return "اقلام تحویل با فاکتور سازگار نیست.";
        var total = rows.Sum(x => x.Quantity * lines[x.LineId].UnitCost);
        if (freight > 0 && total <= 0) return "برای سرشکن کردن کرایه، ارزش محموله باید مثبت باشد.";
        return await db.RunAtomicAsync(async () =>
        {
            decimal cumulative = 0, allocated = 0;
            foreach (var row in rows.OrderBy(x => x.LineId))
            {
                cumulative += row.Quantity * lines[row.LineId].UnitCost;
                var target = freight == 0 ? 0 : decimal.Round(cumulative / total * freight, 0, MidpointRounding.AwayFromZero);
                var share = target - allocated;
                allocated = target;
                var error = await SaveLineAsync(row.RequestId, warehouse, lines[row.LineId].ItemId,
                    date, row.Quantity, row.Code, row.LineId, share, carrier, notes);
                if (error != null) return error;
            }
            return null;
        });
    }

    public async Task<string?> IssueAsync(Guid request, Guid warehouse, Guid item, DateTime? date,
        decimal? quantity, string? code, Guid? recipientId, string? notes = null, Guid? saleLineId = null)
    {
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (notes?.Length > 500) return "توضیحات حواله حداکثر ۵۰۰ نویسه است.";

        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year || date == null ||
            quantity is not decimal qty || qty <= 0 || qty > 999999999.999m || decimal.Round(qty, 3) != qty)
            return "انبار، کالا، تاریخ، تعداد مثبت را بررسی کنید.";

        try
        {
            return await db.RunAtomicAsync(async () =>
            {
                var previous = await db.Query<StockIssue>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == request);
                if (previous != null)
                    return previous.CompanyId == company && previous.FiscalYearId == year && previous.ItemId == item &&
                        previous.WarehouseId == warehouse && previous.Date == date.Value.Date && previous.Quantity == qty &&
                        previous.GoodsSaleLineId == saleLineId && previous.Notes == notes && previous.CancelledAtUtc == null && previous.RecipientId == recipientId ? null : "این درخواست قبلاً ثبت شده است.";
                if (!await db.Query<FiscalYear>().AnyAsync(x => x.Id == year && x.CompanyId == company && !x.IsClosed &&
                    x.StartDate <= date.Value.Date && x.EndDate >= date.Value.Date) ||
                    !await db.Query<StorageWarehouse>().AnyAsync(x => x.CompanyId == company && x.Id == warehouse && x.IsActive) ||
                    !await db.Query<StockItem>().AnyAsync(x => x.CompanyId == company && x.Id == item && x.IsActive))
                    return "سال مالی باز، تاریخ معتبر، انبار و کالای فعال را انتخاب کنید.";

                string? saleNumber = null;
                if (saleLineId.HasValue)
                {
                    var invoice = await db.Query<GoodsSale>().Include(x => x.Lines).FirstOrDefaultAsync(x =>
                        x.CompanyId == company && x.FiscalYearId == year && x.VoucherId != null &&
                        x.Lines.Any(l => l.Id == saleLineId));
                    var line = invoice?.Lines.Single(x => x.Id == saleLineId);
                    if (invoice == null || line == null || line.ItemId != item || date.Value.Date < invoice.InvoiceDate ||
                        recipientId != invoice.CustomerId) return "برگه مبنای فروش یا تاریخ تحویل معتبر نیست.";
                    var delivered = await db.Query<StockIssue>().Where(x => x.GoodsSaleLineId == saleLineId &&
                        x.CancelledAtUtc == null).SumAsync(x => x.Quantity);
                    if (qty > line.Quantity - delivered) return "تعداد از مانده قابل تحویل فاکتور بیشتر است.";
                    saleNumber = invoice.Code;
                }
                string? recipient = null;
                if (recipientId.HasValue)
                {
                    recipient = await db.Query<PersonCompanyRole>().Where(x => x.CompanyId == company && x.PersonId == recipientId)
                        .Select(x => x.Person.Name).FirstOrDefaultAsync();
                    if (recipient == null) return "شخص انتخاب‌شده در شرکت جاری موجود نیست.";
                }
                var openings = await db.Query<StockOpening>().AsNoTracking().Where(x => x.CompanyId == company &&
                    x.FiscalYearId == year && x.ItemId == item && x.WarehouseId == warehouse && x.Date <= date.Value.Date).ToListAsync();
                var receipts = db.Query<StockReceipt>().Where(x => x.CompanyId == company && x.FiscalYearId == year &&
                    x.ItemId == item && x.WarehouseId == warehouse && x.CancelledAtUtc == null && x.Date <= date.Value.Date);
                var issues = db.Query<StockIssue>().Where(x => x.CompanyId == company && x.FiscalYearId == year &&
                    x.ItemId == item && x.WarehouseId == warehouse && x.CancelledAtUtc == null);
                if (await issues.AnyAsync(x => x.Date > date.Value.Date)) return "تاریخ خروج قبل از خروج قیمت‌گذاری‌شده بعدی است.";
                var balance = openings.Sum(x => x.Quantity) + await receipts.SumAsync(x => x.Quantity) - await issues.SumAsync(x => x.Quantity);
                if (qty > balance) return $"موجودی قابل خروج: {Persian.Digits(balance.ToString("#,##0.###"))}";
                if (await receipts.AnyAsync(x => x.PurchaseInvoiceLineId == null))
                    return "برای این کالا حواله ورود مستقل بدون بهای ثبت‌شده وجود دارد. محاسبه بهای خروج ممکن نیست.";
                var receiptIds = receipts.Select(x => (Guid?)x.Id);
                var debits = db.Query<AccountingVoucher>().Where(x => x.CompanyId == company && x.FiscalYearId == year &&
                    x.SourceModule == AccountingSourceKey.PurchaseModule && x.SourceEvent == "Receipt" &&
                    receiptIds.Contains(x.SourceRecordId)).SelectMany(x => x.Lines);
                var value = openings.Sum(x => x.TotalToman) + await debits.SumAsync(x => x.Debit) - await issues.SumAsync(x => x.CostToman);
                var cost = qty == balance ? value : decimal.Round(qty / balance * value, 0, MidpointRounding.AwayFromZero);
                if (cost < 0 || cost > 999999999999999999m) return "ارزش موجودی قابل ثبت نیست.";
                var number = await codes.ResolveAsync<StockIssue>(code, scope: x => x.CompanyId == company && x.FiscalYearId == year);
                if (!number.IsValid) return number.Error;
                if (cost > 0)
                {
                    var description = saleNumber == null ? $"خروج مصرف داخلی {number.Value}" : $"حواله خروج {number.Value} · فاکتور فروش {saleNumber}";
                    var result = await GoodsPosting.StageAsync(db, company, year, request, date.Value, "Issue", description,
                        cost, saleNumber == null ? AccountUsageRole.InternalIssueExpense : AccountUsageRole.GoodsIssueCost,
                        AccountUsageRole.GoodsIssueInventory);
                    if (result.Error != null) return result.Error;
                }
                db.Add(new StockIssue { GoodsSaleLineId = saleLineId, Id = request, CompanyId = company, FiscalYearId = year, WarehouseId = warehouse,
                    ItemId = item, Date = date.Value.Date, Code = number.Value!, Quantity = qty, CostToman = cost, RecipientId = recipientId, Recipient = recipient == null ? "" : recipient.Substring(0, Math.Min(160, recipient.Length)), Notes = notes });
                await db.SaveChangesAsync();
                return null;
            });
        }
        catch (DbUpdateException) { return "ثبت هم‌زمان یا شماره تکراری؛ فهرست را بازخوانی کنید."; }
        catch (System.Data.Common.DbException) { return "ثبت کامل نشد. فهرست را بازخوانی کنید و دوباره تلاش کنید."; }
    }

    public Task<Dictionary<Guid,decimal>> DeliveredAsync() => db.Query<StockIssue>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId &&
            x.GoodsSaleLineId.HasValue && x.CancelledAtUtc == null).GroupBy(x => x.GoodsSaleLineId!.Value)
        .Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Quantity) }).ToDictionaryAsync(x => x.Id,x => x.Qty);

    public Task<List<Person>> RecipientsAsync() => db.Query<PersonCompanyRole>().AsNoTracking()
        .Where(x => x.CompanyId == current.CompanyId).Select(x => x.Person).OrderBy(x => x.Name).ToListAsync();

    public Task<string?> CancelIssueAsync(Guid id, string? reason) => db.RunAtomicAsync(async () =>
    {
        db.ResetTracking();
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 300) return "علت ابطال را در حداکثر ۳۰۰ نویسه وارد کنید.";
        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year ||
            !await db.Query<FiscalYear>().AnyAsync(x => x.Id == year && x.CompanyId == company && !x.IsClosed))
            return "سال مالی باید باز باشد.";
        var active = db.Query<StockIssue>().Where(x => x.CompanyId == company && x.FiscalYearId == year && x.CancelledAtUtc == null);
        var issue = await active.SingleOrDefaultAsync(x => x.Id == id);
        if (issue == null) return "حواله فعال پیدا نشد.";
        var last = await active.Where(x => x.WarehouseId == issue.WarehouseId && x.ItemId == issue.ItemId)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Select(x => x.Id).FirstAsync();
        if (last != id) return "ابتدا خروج‌های بعدی همین کالا و انبار را ابطال کنید تا بهای خروج معتبر بماند.";
        var voucher = await db.Query<AccountingVoucher>().Include(x => x.Lines).SingleOrDefaultAsync(x =>
            x.CompanyId == company && x.FiscalYearId == year && x.SourceModule == AccountingSourceKey.GoodsModule &&
            x.SourceEvent == "Issue" && x.SourceRecordId == id);
        if (voucher?.Status == VoucherStatus.Posted) return "سند مالی خروج قطعی است.";
        if (voucher != null)
        {
            foreach (var entry in voucher.Lines.ToList()) db.Remove(entry);
            db.Remove(voucher);
        }
        issue.CancelledAtUtc = DateTime.UtcNow;
        issue.CancelledBy = current.UserName;
        issue.CancellationReason = reason;
        await db.SaveChangesAsync();
        return null;
    });

    public Task<string?> CancelAsync(Guid receiptId, string? reason) => db.RunAtomicAsync(async () =>
    {
        db.ResetTracking();
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > StockReceipt.CancellationReasonMaxLength)
            return "علت ابطال را با حداکثر ۳۰۰ نویسه وارد کنید.";

        if (current.CompanyId is not Guid company || current.FiscalYearId is not Guid year ||
            !await db.Query<FiscalYear>().AnyAsync(x => x.CompanyId == company && x.Id == year && !x.IsClosed))
            return "ابطال حواله فقط در سال مالی بازِ همین شرکت ممکن است.";

        var receipt = await db.Query<StockReceipt>().FirstOrDefaultAsync(
            x => x.Id == receiptId && x.CompanyId == company && x.FiscalYearId == year);
        if (receipt is null) return "حواله پیدا نشد.";
        if (receipt.CancelledAtUtc is not null) return "این حواله قبلاً ابطال شده است.";

        if (await db.Query<StockIssue>().Where(x => x.CancelledAtUtc == null).AnyAsync(x => x.CompanyId == company && x.FiscalYearId == year &&
            x.WarehouseId == receipt.WarehouseId && x.ItemId == receipt.ItemId && x.Date >= receipt.Date))
            return "این ورود مبنای بهای یک خروج ثبت‌شده است.";
        if (receipt.FreightPaidAtUtc.HasValue) return "پرداخت کرایه این حواله تأیید شده است. ابتدا پرداخت باید در مالی بررسی شود.";
        if (receipt.PurchaseInvoiceLineId is Guid lineId)
        {
            var line = await db.Query<PurchaseInvoiceLine>().SingleAsync(x => x.Id == lineId);
            var active = await db.Query<StockReceipt>().Where(x => x.PurchaseInvoiceLineId == lineId && x.CancelledAtUtc == null)
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefaultAsync();
            if (active != receipt.Id) return "ابتدا حواله‌های بعدی همین قلم خرید را ابطال کنید.";
            var voucher = await db.Query<AccountingVoucher>().Include(x => x.Lines).SingleOrDefaultAsync(x =>
                x.SourceModule == AccountingSourceKey.PurchaseModule && x.SourceEvent == "Receipt" && x.SourceRecordId == receipt.Id);
            if (voucher?.Status == VoucherStatus.Posted) return "سند مالی حواله قطعی است.";
            if (voucher != null)
            {
                foreach (var entry in voucher.Lines.ToList()) db.Remove(entry);
                db.Remove(voucher);
            }
            line.Received -= receipt.Quantity;
        }
        receipt.CancelledAtUtc = DateTime.UtcNow;
        receipt.CancelledBy = current.UserName;
        receipt.CancellationReason = reason;
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return "وضعیت حواله تغییر کرده است. فهرست را تازه‌سازی کنید.";
        }
        catch (DbUpdateException)
        {
            db.ResetTracking();
            return "ابطال ذخیره نشد. دوباره تلاش کنید.";
        }
    });

    public async Task<List<StockMovement>> MovementsAsync(bool includeCancelled = false, bool includeCancelledIssues = false)
    {
        var receipts = db.Query<StockReceipt>().AsNoTracking()
            .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId);
        if (!includeCancelled) receipts = receipts.Where(x => x.CancelledAtUtc == null);

        var receiptsWithInvoice = from receipt in receipts
            join line in db.Query<PurchaseInvoiceLine>() on receipt.PurchaseInvoiceLineId equals (Guid?)line.Id into lines
            from line in lines.DefaultIfEmpty()
            join invoice in db.Query<PurchaseInvoice>() on (Guid?)line.PurchaseInvoiceId equals (Guid?)invoice.Id into invoices
            from invoice in invoices.DefaultIfEmpty()
            select new { receipt, InvoiceCode = invoice == null ? null : invoice.Code };
        var movements = await receiptsWithInvoice.Select(x => new StockMovement(x.receipt.WarehouseId, x.receipt.ItemId, x.receipt.Date, x.receipt.Code,
            x.receipt.Quantity, false, x.receipt.Id, x.receipt.CancelledAtUtc, x.receipt.CancellationReason, x.InvoiceCode, x.receipt.CreatedAt, 0, null, x.receipt.Notes)).ToListAsync();

        // The receipt list uses the same projection, but has no opening rows.
        if (!includeCancelled)
        {
            var openings = await db.Query<StockOpening>().AsNoTracking()
                .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId)
                .Select(x => new StockMovement(x.WarehouseId, x.ItemId, x.Date, "", x.Quantity,
                    true, x.Id, null, null, null, x.CreatedAt, 0, null, null)).ToListAsync();
            movements.AddRange(openings);
        }

        if (!includeCancelled)
        {
            var issues = await db.Query<StockIssue>().Where(x => includeCancelledIssues || x.CancelledAtUtc == null).AsNoTracking()
                .Where(x => x.CompanyId == current.CompanyId && x.FiscalYearId == current.FiscalYearId)
                .Select(x => new StockMovement(x.WarehouseId, x.ItemId, x.Date, x.Code, -x.Quantity,
                    false, x.Id, x.CancelledAtUtc, x.CancellationReason, null, x.CreatedAt, x.CostToman, x.Recipient, x.Notes)).ToListAsync();
            movements.AddRange(issues);
        }
        return movements.OrderBy(x => x.Date).ThenByDescending(x => x.Opening).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id).ToList();
    }
}

public sealed record InvoiceDeliveryQuantity(Guid LineId, Guid RequestId, decimal Quantity, string? Code);
