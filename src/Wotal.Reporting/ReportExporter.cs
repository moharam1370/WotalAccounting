using Wotal.SharedKernel;
using System.IO.Compression;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
namespace Wotal.Reporting;

public static class ReportExporter
{
    /// <summary>
    /// خروجی گزارش با واحد انتخابی؛ سازنده گزارش باید همه مبالغ را از options عبور دهد.
    /// مبالغ ورودی تومان هستند و ذخیره دیتابیس تغییری نمی‌کند.
    /// </summary>
    public static (byte[] Data, string Name, string Mime) Export(
        string type, Func<ReportMoneyOptions, IDocument> createReport,
        string baseName, MoneyUnit unit)
    {
        ArgumentNullException.ThrowIfNull(createReport);
        return Export(type, createReport(new ReportMoneyOptions(unit)), baseName);
    }

    public static (byte[] Data, string Name, string Mime) Export(string type, IDocument doc, string baseName)
    {
        if (type == "pdf") return (doc.GeneratePdf(), baseName + ".pdf", "application/pdf");

        var pages = doc.GenerateImages(new ImageGenerationSettings
        {
            ImageFormat = ImageFormat.Jpeg,
            ImageCompressionQuality = ImageCompressionQuality.High,
            RasterDpi = 150
        }).ToList();

        if (pages.Count == 1) return (pages[0], baseName + ".jpg", "image/jpeg");

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            for (int i = 0; i < pages.Count; i++)
            {
                using var es = zip.CreateEntry($"page-{i + 1}.jpg").Open();
                es.Write(pages[i]);
            }
        return (ms.ToArray(), baseName + ".zip", "application/zip");
    }
}
