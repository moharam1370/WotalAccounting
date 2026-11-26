# Wotal

Modular Monolith روی .NET 10 با Blazor (MudBlazor)، EF Core و SQL Server.

## اجرا (اولین بار)
در Visual Studio: پروژه‌ی `Wotal.Web` را Startup Project کنید، در **Package Manager Console** هر دو دستور را بزنید:
```
Add-Migration Initial -Project Wotal.Data.SqlServer -StartupProject Wotal.Web -Context WotalDbContext -OutputDir Migrations
Update-Database -Project Wotal.Data.SqlServer -StartupProject Wotal.Web -Context WotalDbContext
```
سپس F5. (معادل CLI: `dotnet ef migrations add Initial -p src/Wotal.Data.SqlServer -s src/Wotal.Web -c WotalDbContext -o Migrations`)
ورود: کاربر `admin` و رمز `Admin12345` (در appsettings بخش Seed؛ بلافاصله عوض کنید).
رشته‌ی اتصال: `src/Wotal.Web/appsettings.json`. در حالت Development مایگریشن‌ها خودکار اعمال می‌شوند؛ در Production با
`dotnet ef database update` یا اسکریپت SQL (`dotnet ef migrations script`).

## ساختار
- `Wotal.SharedKernel` پایه (Entity، ModuleBase، Persian/Jalali)، `Wotal.Contracts` قراردادهای بین ماژول‌ها
- `Wotal.Data` + `Wotal.Data.SqlServer` (یک DbContext، Schema جدا برای ماژول؛ برای Postgres پروژه‌ی `Wotal.Data.PostgreSql` اضافه می‌شود)
- `Wotal.<Module>` هر ماژول یک پروژه؛ منو و مجوزها در `<Module>Module.cs` تعریف می‌شود و منو از روی آن‌ها ساخته می‌شود
- `Wotal.Reporting` (QuestPDF)، `Wotal.UI` (پوسته، تم‌ها، تقویم شمسی)، `Wotal.Web` (میزبان)

## ماژول جدید / صفحه‌ی جدید
1. منو: آیتم‌ها در `<Module>Module.cs` (آدرس پیش‌فرض `/m/<key>/<slug>` به صفحه‌ی «در دست ساخت» می‌رود).
2. صفحه‌ی واقعی: یک `@page "/m/<key>/<slug>"` در `Wotal.Web/Components/Pages/<Module>/` بسازید.
3. موجودیت‌ها: اسمبلی ماژول را به `ModuleAssemblies` در `WotalDbContext` اضافه و Migration جدید بسازید.

## IIS
- .NET 10 Hosting Bundle، ویژگی WebSocket Protocol در Windows Features، App Pool با «No Managed Code»، Always Running و Preload.
- کاربر App Pool (`IIS AppPool\<name>`) باید به پوشه‌های `Storage` (appsettings) دسترسی Modify داشته باشد و به SQL Server هم (یا SQL Login در رشته‌ی اتصال).
- کلیدهای Data Protection و فایل‌ها بیرون از پوشه‌ی برنامه نگهداری می‌شوند. `/health` برای پایش.

## هنوز ساخته نشده
فیلتر شرکت و سال مالی (`ICompanyScoped`)، مدیریت کاربران و مجوزها (UI)، ذخیره‌ی فایل، لاگ فایلی (Serilog)، تست معماری.
