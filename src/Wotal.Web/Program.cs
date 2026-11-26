using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using MudBlazor.Services;
using Wotal.Data;
using Wotal.Data.SqlServer;
using Wotal.Finance.Services;
using Wotal.Platform.Domain;
using Wotal.Platform.Services;
using Wotal.Reporting;
using Wotal.SharedKernel;
using Wotal.UI.Services;
using Wotal.Web.Components;
using Wotal.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
// سرویس‌های MudBlazor برای فرم و دیالوگ؛ اعلان‌ها توسط WotalToastService مدیریت می‌شوند.
builder.Services.AddMudServices();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHealthChecks();

// دیتابیس
builder.Services.AddWotalSqlServer(cfg.GetConnectionString("Default")!);
builder.Services.AddScoped<ICurrentContext, CurrentContext>();
builder.Services.AddScoped<WorkspaceAccess>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, WorkspaceCircuitHandler>();

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[]
    {
        "finance.accounts", "finance.bank-accounts", "finance.cheques",
        "finance.purchase-invoices", "finance.vouchers", "finance.sales-invoices", "warehouse.catalog", "warehouse.opening-stock", "warehouse.stock", "warehouse.receipts", "warehouse.issues", "warehouse.cancel", "warehouse.card"
    })
        options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
            context.User.IsInRole("Admin") || context.User.HasClaim("perm", permission)));
});
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<WotalToastService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<NumericCodeService>();
builder.Services.AddScoped(typeof(CrudService<>));
builder.Services.AddScoped<AccountingVoucherService>();
builder.Services.AddScoped<Wotal.Warehouse.Services.WarehouseCatalogService>();
builder.Services.AddScoped<Wotal.Warehouse.Services.StockOpeningService>();
builder.Services.AddScoped<Wotal.Warehouse.Services.StockReceiptService>();
builder.Services.AddScoped<Wotal.Warehouse.Services.GoodsSaleService>();
builder.Services.AddScoped<SalesInvoiceService>();
builder.Services.AddScoped<Wotal.Warehouse.Services.PurchaseInvoiceService>();
builder.Services.AddScoped<FinanceChequeService>();
builder.Services.AddScoped<FinanceChequeReminderService>();
builder.Services.AddScoped<FinanceBankCatalogService>();
builder.Services.AddScoped<FinanceBankAccountService>();
builder.Services.AddScoped<FinanceChequeVoucherService>();
builder.Services.AddScoped<PersonDirectoryService>();
builder.Services.AddScoped<CounterpartyDirectoryService>();
builder.Services.AddScoped<AccountCatalogService>();

// ماژول‌ها (هر ماژول جدید یک خط اینجا)
builder.Services.AddSingleton<IModuleDefinition, Wotal.Platform.PlatformModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Hr.HrModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Finance.FinanceModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Quality.QualityModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Payroll.PayrollModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Warehouse.WarehouseModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Production.ProductionModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Crm.CrmModule>();
builder.Services.AddSingleton<IModuleDefinition, Wotal.Design.DesignModule>();

// احراز هویت
builder.Services.AddIdentity<AppUser, AppRole>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireNonAlphanumeric = false; // نماد ویژه الزامی نیست
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<WotalDbContext>().AddDefaultTokenProviders()
 .AddClaimsPrincipalFactory<AppClaimsFactory>()
 .AddErrorDescriber<PersianIdentityErrorDescriber>();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/login";
    o.AccessDeniedPath = "/access-denied";
    o.ExpireTimeSpan = TimeSpan.FromHours(12);
    o.SlidingExpiration = true;
});

// کلیدهای Data Protection بیرون از پوشه‌ی برنامه (با Publish یا Recycle از بین نروند)
var keys = cfg["Storage:DataProtectionKeys"];
if (!string.IsNullOrWhiteSpace(keys))
{
    Directory.CreateDirectory(keys);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keys)).SetApplicationName("Wotal");
}

builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

ReportSetup.Init();

var app = builder.Build();

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/error", createScopeForErrors: true); app.UseHsts(); }
app.UseHttpsRedirection();
app.Use(async (http, next) =>
{
    if (http.Request.Path.StartsWithSegments("/work"))
    {
        if (!WorkspaceAccess.TryParsePath(http.Request.Path, out _, out _, out var prefix, out var rest))
        {
            http.Response.Redirect("/workspace");
            return;
        }
        if (!http.Request.Path.Value!.EndsWith('/') && rest == "/" && http.Request.Path == prefix)
        {
            http.Response.Redirect(prefix + "/" + http.Request.QueryString);
            return;
        }
        http.Request.PathBase = http.Request.PathBase.Add(prefix);
        http.Request.Path = rest;
    }
    await next(http);
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(async (http, next) =>
{
    var request = http.Request;
    var principal = http.User;
    var hasWorkspace = WorkspaceAccess.TryParsePath(request.PathBase, out var company, out var year, out _, out _);
    var setupPage = request.Path == "/m/platform/companies" || request.Path == "/m/platform/fiscal-years";
    if (principal.Identity?.IsAuthenticated == true && (hasWorkspace || setupPage))
    {
        var access = http.RequestServices.GetRequiredService<WorkspaceAccess>();
        if (!await access.IsCurrentAsync(principal))
        {
            await http.RequestServices.GetRequiredService<SignInManager<AppUser>>().SignOutAsync();
            http.Response.Redirect("/login");
            return;
        }

        if (hasWorkspace && (await access.ListAsync(principal, company, year)).Count == 0)
        {
            if (request.Path.StartsWithSegments("/_blazor")) http.Response.StatusCode = StatusCodes.Status403Forbidden;
            else http.Response.Redirect("/workspace");
            return;
        }
    }
    if (!hasWorkspace && principal.Identity?.IsAuthenticated == true &&
        (request.Path == "/" || request.Path.StartsWithSegments("/m")))
    {
        if (!setupPage || !principal.IsInRole("Admin"))
        {
            http.Response.Redirect("/workspace");
            return;
        }
    }
    await next(http);
});
app.UseAuthorization();
app.UseAntiforgery();

if (app.Environment.IsDevelopment() || cfg.GetValue<bool>("Testing:EnableOperationalReset"))
    OperationalReset.Map(app);

app.MapHealthChecks("/health").AllowAnonymous();
app.MapGet("/logout", async (SignInManager<AppUser> s) => { await s.SignOutAsync(); return Results.Redirect("/login"); }).AllowAnonymous();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

using (var scope = app.Services.CreateScope())
    await Seeder.RunAsync(scope.ServiceProvider, cfg, app.Environment);

app.Run();
