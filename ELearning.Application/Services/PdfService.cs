using PuppeteerSharp;
using PuppeteerSharp.Media;

namespace ELearning.Application.Services;

public interface IPdfService
{
    Task<byte[]> GeneratePdfFromHtmlAsync(string html, bool landscape = true);
}

public class PdfService : IPdfService
{
    private static bool _browserDownloaded = false;
    private static readonly SemaphoreSlim _downloadLock = new(1, 1);

    public async Task<byte[]> GeneratePdfFromHtmlAsync(string html, bool landscape = true)
    {
        // Ensure browser is downloaded (only once)
        await EnsureBrowserDownloadedAsync();

        // Launch browser
        await using var browser = await Puppeteer.LaunchAsync(new LaunchOptions
        {
            Headless = true,
            Args = new[] { "--no-sandbox", "--disable-setuid-sandbox" }
        });

        // Create a new page
        await using var page = await browser.NewPageAsync();

        // Set the HTML content
        await page.SetContentAsync(html, new NavigationOptions
        {
            WaitUntil = new[] { WaitUntilNavigation.Networkidle0 }
        });

        // Wait a bit for any fonts/styles to load
        await Task.Delay(500);

        // Set viewport to match A4 landscape dimensions
        await page.SetViewportAsync(new ViewPortOptions
        {
            Width = 1122,  // A4 landscape width in pixels at 96 DPI
            Height = 794   // A4 landscape height in pixels at 96 DPI
        });

        // Generate PDF to fit the page
        var pdfBytes = await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            Landscape = landscape,
            PrintBackground = true,
            Scale = 0.95m,
            MarginOptions = new MarginOptions
            {
                Top = "0mm",
                Bottom = "0mm",
                Left = "0mm",
                Right = "0mm"
            }
        });

        return pdfBytes;
    }

    private static async Task EnsureBrowserDownloadedAsync()
    {
        if (_browserDownloaded) return;

        await _downloadLock.WaitAsync();
        try
        {
            if (_browserDownloaded) return;

            var browserFetcher = new BrowserFetcher();
            await browserFetcher.DownloadAsync();
            _browserDownloaded = true;
        }
        finally
        {
            _downloadLock.Release();
        }
    }
}
