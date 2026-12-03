using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Community.Forms.Email2Pdf.Rendering;

namespace Umbraco.Community.Forms.Email2Pdf.Composing
{
    /// <summary>Starts Chrome in the background at startup, without delaying the site.</summary>
    internal sealed class ChromeWarmUp(IHtmlToPdfRenderer renderer, IOptions<Email2PdfOptions> options, ILogger<ChromeWarmUp> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!options.Value.StartChromeOnStartup || renderer is not ChromeHtmlToPdfRenderer chrome)
            {
                return;
            }

            try
            {
                await chrome.WarmUpAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                // Already logged by the renderer; the first PDF will try again.
                logger.LogDebug(ex, "Email2Pdf: Chrome warm-up failed");
            }
        }
    }
}
