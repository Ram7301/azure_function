using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;

namespace WebsiteWatcher;


public class PdfCreatore(ILogger<PdfCreatore> logger)
{
    [Function(nameof(PdfCreatore))]
    public async Task Run([SqlTrigger("dbo.Website", "WebsiteWatcherDb")] SqlChange<Website>[] changes)
    {

        logger.LogInformation("Processing changes...");

        foreach (var change in changes)
        {

            if (change.Operation == SqlChangeOperation.Insert)
            {
               logger.LogInformation("Starting PDF conversion for website {WebsiteId}.", change.Item.Id);
               var pdfStream = await ConvertPageToPdf(change.Item.Url);

               logger.LogInformation("PDF created for website {WebsiteId}: {Length} bytes.", change.Item.Id, pdfStream.Length);
            }
        }

    }

    private async Task<Stream> ConvertPageToPdf(string url)
    {
        var browserFetcher = new BrowserFetcher();
        logger.LogInformation("Downloading or checking the browser installation.");
        await browserFetcher.DownloadAsync();
        logger.LogInformation("Browser installation ready. Launching browser.");
        await using var browser = await Puppeteer.LaunchAsync(new LaunchOptions { Headless = true });

        logger.LogInformation("Browser launched. Opening page.");
        var page = await browser.NewPageAsync();
        logger.LogInformation("Navigating to the website.");
        await page.GoToAsync(url);
        logger.LogInformation("Page loaded. Waiting for fonts.");
        await page.EvaluateExpressionHandleAsync("document.fonts.ready");

        logger.LogInformation("Fonts ready. Generating PDF.");
        var result = await page.PdfStreamAsync();
        result.Position = 0;
        return result;

    }
}

