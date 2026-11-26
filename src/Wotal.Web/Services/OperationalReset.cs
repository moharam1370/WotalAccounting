using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Wotal.Data;

namespace Wotal.Web.Services;

internal static class OperationalReset
{
    internal static void Map(WebApplication app) =>
        app.MapPost("/test-tools/reset-operations", ResetAsync)
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

    private static async Task<IResult> ResetAsync(HttpContext http, IAntiforgery csrf, WotalDbContext db,
        ILogger<WotalDbContext> log, CancellationToken token)
    {
        if (!await csrf.IsRequestValidAsync(http) || !http.Request.HasFormContentType)
            return Results.BadRequest("درخواست معتبر نیست.");
        var form = await http.Request.ReadFormAsync(token);
        if (form["confirmation"].ToString().Trim() != "حذف عملیات")
            return Results.BadRequest("عبارت تأیید صحیح نیست. به پروفایل برگردید.");

        const string sql = """
            DELETE FROM [fin].[InvoiceChequeAllocations] WITH (TABLOCKX);
            DELETE FROM [fin].[ChequeVouchers] WITH (TABLOCKX);
            DELETE FROM [wh].[StockReceipts] WITH (TABLOCKX);
            DELETE FROM [wh].[StockIssues] WITH (TABLOCKX);
            DELETE FROM [wh].[StockOpenings] WITH (TABLOCKX);
            DELETE FROM [wh].[StockOpeningSheets] WITH (TABLOCKX);
            DELETE FROM [wh].[GoodsSaleLines] WITH (TABLOCKX);
            DELETE FROM [wh].[PurchaseInvoiceLines] WITH (TABLOCKX);
            DELETE FROM [wh].[GoodsSales] WITH (TABLOCKX);
            DELETE FROM [wh].[PurchaseInvoices] WITH (TABLOCKX);
            DELETE FROM [fin].[SalesInvoices] WITH (TABLOCKX);
            DELETE FROM [fin].[Cheques] WITH (TABLOCKX);
            DELETE FROM [fin].[VoucherLines] WITH (TABLOCKX);
            DELETE FROM [fin].[Vouchers] WITH (TABLOCKX);
            """;
        try
        {
            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(token);
                await db.Database.ExecuteSqlRawAsync(sql, token);
                await tx.CommitAsync(token);
            });
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            log.LogError(ex, "Operational reset failed");
            return Results.Problem("پاک‌سازی تأیید نشد. وضعیت پایگاه داده را بررسی کنید.");
        }
        return Results.LocalRedirect("/workspace");
    }
}
