using Microsoft.EntityFrameworkCore;
using Wotal.Finance.Domain;
using Wotal.SharedKernel;

namespace Wotal.Finance.Services;

/// <summary>ایجاد یک‌باره فهرست اولیه بانک‌ها. اجرای مکرر اطلاعات کاربر را بازنویسی نمی‌کند.</summary>
public sealed class FinanceBankCatalogService(IWotalDb db)
{
    private static readonly string[] InitialBankNames =
    [
        "بانک ملی ایران",
        "بانک سپه",
        "بانک ملت",
        "بانک تجارت",
        "بانک صادرات ایران",
        "بانک رفاه کارگران",
        "بانک کشاورزی",
        "بانک مسکن",
        "بانک صنعت و معدن",
        "بانک توسعه صادرات ایران",
        "بانک توسعه تعاون",
        "پست بانک ایران",
        "بانک اقتصادنوین",
        "بانک پاسارگاد",
        "بانک پارسیان",
        "بانک سامان",
        "بانک سرمایه",
        "بانک سینا",
        "بانک شهر",
        "بانک دی",
        "بانک ایران زمین",
        "بانک گردشگری",
        "بانک خاورمیانه",
        "بانک کارآفرین",
        "بانک قرض‌الحسنه مهر ایران",
        "بانک قرض‌الحسنه رسالت",
        "بانک مشترک ایران و ونزوئلا"
    ];

    public Task<List<FinanceBank>> ListAsync() =>
        db.Query<FinanceBank>().AsNoTracking()
            .Where(x => x.IsActive).OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .ToListAsync();

    public async Task EnsureInitialBanksAsync()
    {
        // بانک مرجع سراسری است، نه وابسته به شرکت یا سال مالی.
        // اگر قبلاً حتی یک بانک (از جمله حذف نرم) ثبت شده باشد، اطلاعات موجود دست‌نخورده می‌ماند.
        if (await db.Query<FinanceBank>().IgnoreQueryFilters().AnyAsync()) return;
        for (var i = 0; i < InitialBankNames.Length; i++)
        {
            db.Add(new FinanceBank
            {
                Code = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                Name = InitialBankNames[i], DisplayOrder = i + 1, IsActive = true
            });
        }
        await db.SaveChangesAsync();
    }
}
