using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Wotal.Platform.Domain;
using Wotal.SharedKernel;

namespace Wotal.Data;

public class WotalDbContext(DbContextOptions<WotalDbContext> options, ICurrentContext ctx)
    : IdentityDbContext<AppUser, AppRole, Guid>(options), IWotalDb
{
    // هر ماژولی که موجودیت دارد، اسمبلی‌اش اینجا اضافه می‌شود تا تنظیمات EF آن اعمال شود
    private static readonly Assembly[] ModuleAssemblies =
    [
        typeof(Wotal.Platform.PlatformModule).Assembly,
        typeof(Wotal.Finance.FinanceModule).Assembly,
        typeof(Wotal.Warehouse.WarehouseModule).Assembly
    ];

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("plt");
        foreach (var a in ModuleAssemblies) b.ApplyConfigurationsFromAssembly(a);

        var common = typeof(WotalDbContext).GetMethod(nameof(Common), BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var et in b.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
            common.MakeGenericMethod(et.ClrType).Invoke(null, [b]);
    }

    private static void Common<T>(ModelBuilder b) where T : Entity
    {
        b.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
        b.Entity<T>().Property(e => e.RowStamp).IsConcurrencyToken();
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        foreach (var e in ChangeTracker.Entries<Entity>())
        {
            if (e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            {
                if ((ctx.CompanyId is Guid company && e.Entity is ICompanyScoped companyRow && companyRow.CompanyId != company) ||
                    (ctx.FiscalYearId is Guid year && e.Entity is IFiscalYearScoped yearRow && yearRow.FiscalYearId != year))
                    throw new DbUpdateException("رکورد به شرکت یا سال مالی فعال تعلق ندارد.");
            }
            switch (e.State)
            {
                case EntityState.Added:
                    e.Entity.CreatedAt = now; e.Entity.CreatedBy = ctx.UserName; break;
                case EntityState.Deleted:   // حذف نرم
                    e.State = EntityState.Modified; e.Entity.IsDeleted = true;
                    e.Entity.ModifiedAt = now; e.Entity.ModifiedBy = ctx.UserName; e.Entity.RowStamp = Guid.NewGuid(); break;
                case EntityState.Modified:
                    e.Entity.ModifiedAt = now; e.Entity.ModifiedBy = ctx.UserName; e.Entity.RowStamp = Guid.NewGuid(); break;
            }
        }
        return base.SaveChangesAsync(ct);
    }

    IQueryable<T> IWotalDb.Query<T>()
    {
        IQueryable<T> query = Set<T>();
        if (ctx.CompanyId is Guid company && typeof(ICompanyScoped).IsAssignableFrom(typeof(T)))
            query = query.Where(x => EF.Property<Guid>(x, nameof(ICompanyScoped.CompanyId)) == company);
        if (ctx.FiscalYearId is Guid year && typeof(IFiscalYearScoped).IsAssignableFrom(typeof(T)))
            query = query.Where(x => EF.Property<Guid>(x, nameof(IFiscalYearScoped.FiscalYearId)) == year);
        return query;
    }
    void IWotalDb.Add<T>(T entity) => Set<T>().Add(entity);
    // در Blazor Server ممکن است DbContext در چند رویداد همان Circuit زنده بماند.
    // اگر نمونه‌ای با همین کلید قبلاً Track شده، اتصال نمونه دوم باعث
    // InvalidOperationException می‌شود. مقادیر را روی همان نمونه اعمال می‌کنیم.
    void IWotalDb.Update<T>(T entity)
    {
        var tracked = TrackedEntry(entity);
        if (tracked is null)
        {
            Set<T>().Update(entity);
            return;
        }

        if (!ReferenceEquals(tracked.Entity, entity))
        {
            // نسخه کاربر مبنای کنترل هم‌زمانی است، حتی اگر DbContext
            // از قبل یک نمونه قدیمی‌تر/جدیدتر از همان رکورد نگه داشته باشد.
            if (entity is Entity source)
                tracked.Property(nameof(Entity.RowStamp)).OriginalValue = source.RowStamp;
            tracked.CurrentValues.SetValues(entity);
        }
    }

    void IWotalDb.Remove<T>(T entity)
    {
        var tracked = TrackedEntry(entity);
        if (tracked is null)
        {
            Set<T>().Remove(entity);
            return;
        }

        if (!ReferenceEquals(tracked.Entity, entity) && entity is Entity source)
            tracked.Property(nameof(Entity.RowStamp)).OriginalValue = source.RowStamp;
        Set<T>().Remove(tracked.Entity);
    }

    private Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<T>? TrackedEntry<T>(T entity)
        where T : class
    {
        if (entity is not Entity source) return null;
        return ChangeTracker.Entries<T>()
            .FirstOrDefault(e => e.Entity is Entity existing && existing.Id == source.Id);
    }
    async Task<string?> IWotalDb.RunAtomicAsync(Func<Task<string?>> operation)
    {
        await using var transaction = await Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var error = await operation();
            if (error is null) await transaction.CommitAsync();
            return error;
        }
        finally { ChangeTracker.Clear(); }
    }

    void IWotalDb.ResetTracking() => ChangeTracker.Clear();
}
