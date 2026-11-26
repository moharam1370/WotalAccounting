using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace Wotal.Reporting;

public static class ReportSetup
{
    public static void Init()
    {
        QuestPDF.Settings.License = LicenseType.Community;   // شرایط لایسنس QuestPDF را بررسی کنید
        var dir = Path.Combine(AppContext.BaseDirectory, "Fonts");
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.ttf"))
        {
            using var s = File.OpenRead(f);
            FontManager.RegisterFont(s);
        }
    }
}
