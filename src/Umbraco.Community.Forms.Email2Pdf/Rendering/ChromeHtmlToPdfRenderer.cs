using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PuppeteerSharp;
using PuppeteerSharp.BrowserData;
using PuppeteerSharp.Media;

namespace Umbraco.Community.Forms.Email2Pdf.Rendering
{
    /// <summary>
    /// Renders HTML to PDF with headless Chrome (via PuppeteerSharp), on Windows, Linux and macOS.
    /// Registered as a singleton: one Chrome process is started on first use (or at startup, see
    /// <see cref="Email2PdfOptions.StartChromeOnStartup"/>), reused for every PDF, restarted if it dies,
    /// and closed with the application.
    /// </summary>
    public sealed class ChromeHtmlToPdfRenderer : IHtmlToPdfRenderer, IAsyncDisposable, IDisposable
    {
        private readonly ILogger<ChromeHtmlToPdfRenderer> _logger;
        private readonly Email2PdfOptions _options;
        private readonly SemaphoreSlim _renderLimit;
        private readonly SemaphoreSlim _browserLock = new(1, 1);
        private IBrowser? _browser;
        private bool _disposed;

        public ChromeHtmlToPdfRenderer(ILogger<ChromeHtmlToPdfRenderer> logger, IOptions<Email2PdfOptions> options, IHostApplicationLifetime lifetime)
        {
            _logger = logger;
            _options = options.Value;
            int concurrency = Math.Max(1, _options.MaxConcurrentRenders);
            _renderLimit = new SemaphoreSlim(concurrency, concurrency);
            lifetime.ApplicationStopping.Register(Dispose);
        }

        public async Task<Stream> RenderAsync(string html, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(html);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.RenderTimeoutSeconds)));

            await _renderLimit.WaitAsync(timeout.Token);
            try
            {
                IBrowser browser = await GetBrowserAsync(timeout.Token);
                await using IPage page = await browser.NewPageAsync().WaitAsync(timeout.Token);

                if (!string.IsNullOrWhiteSpace(_options.CssMediaType))
                {
                    var media = string.Equals(_options.CssMediaType, "print", StringComparison.OrdinalIgnoreCase) ? MediaType.Print : MediaType.Screen;
                    await page.EmulateMediaTypeAsync(media).WaitAsync(timeout.Token);
                }

                await page.SetContentAsync(html, new SetContentOptions
                {
                    WaitUntil = [WaitUntilNavigation.Load],
                    Timeout = (int)TimeSpan.FromSeconds(Math.Max(1, _options.RenderTimeoutSeconds)).TotalMilliseconds,
                }).WaitAsync(timeout.Token);

                byte[] pdf = await page.PdfDataAsync(new PdfOptions
                {
                    Width = Inches(_options.PaperWidth),
                    Height = Inches(_options.PaperHeight),
                    MarginOptions = new MarginOptions
                    {
                        Top = Inches(_options.MarginTop),
                        Bottom = Inches(_options.MarginBottom),
                        Left = Inches(_options.MarginLeft),
                        Right = Inches(_options.MarginRight),
                    },
                    PrintBackground = _options.PrintBackground,
                }).WaitAsync(timeout.Token);

                return new MemoryStream(pdf, writable: false);
            }
            finally
            {
                _renderLimit.Release();
            }
        }

        /// <summary>Downloads (if needed) and starts Chrome now, rather than on the first PDF.</summary>
        public Task WarmUpAsync(CancellationToken cancellationToken = default) => GetBrowserAsync(cancellationToken);

        private async Task<IBrowser> GetBrowserAsync(CancellationToken cancellationToken)
        {
            IBrowser? browser = _browser;
            if (browser is { IsConnected: true })
            {
                return browser;
            }

            await _browserLock.WaitAsync(cancellationToken);
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                if (_browser is { IsConnected: true })
                {
                    return _browser;
                }

                if (_browser != null)
                {
                    _logger.LogWarning("Email2Pdf: Chrome is no longer running; starting it again");
                    await CloseQuietlyAsync(_browser);
                    _browser = null;
                }

                string executablePath = await GetChromeExecutableAsync(cancellationToken);

                var args = new List<string>
                {
                    "--no-sandbox",
                    "--disable-setuid-sandbox",
                    "--disable-gpu",
                    "--disable-dev-shm-usage",
                    "--disable-extensions",
                    "--no-first-run",
                    "--font-render-hinting=none",
                };
                args.AddRange(_options.ChromeArgs.Where(a => !string.IsNullOrWhiteSpace(a)));

                _browser = await Puppeteer.LaunchAsync(new LaunchOptions
                {
                    Headless = true,
                    ExecutablePath = executablePath,
                    Args = args.Distinct().ToArray(),
                    Timeout = 60_000,
                }).WaitAsync(cancellationToken);

                _logger.LogInformation("Email2Pdf: Chrome started ({ChromeVersion}) from {ChromePath}", await _browser.GetVersionAsync(), executablePath);
                return _browser;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Email2Pdf: could not start Chrome");
                throw;
            }
            finally
            {
                _browserLock.Release();
            }
        }

        private async Task<string> GetChromeExecutableAsync(CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(_options.ChromeExecutablePath))
            {
                if (!File.Exists(_options.ChromeExecutablePath))
                {
                    throw new FileNotFoundException("Email2Pdf: ChromeExecutablePath does not exist.", _options.ChromeExecutablePath);
                }

                return _options.ChromeExecutablePath;
            }

            string folder = string.IsNullOrWhiteSpace(_options.ChromeDownloadPath)
                ? Path.Combine(Path.GetTempPath(), "email2pdf-chrome")
                : _options.ChromeDownloadPath;
            Directory.CreateDirectory(folder);

            var fetcher = new BrowserFetcher(new BrowserFetcherOptions { Path = folder, Browser = SupportedBrowser.ChromeHeadlessShell });
            InstalledBrowser? installed = FindInstalled(fetcher);
            if (installed != null)
            {
                return installed.GetExecutablePath();
            }

            // Other processes (another site, app instance or slot) may share this folder: only one downloads at a time.
            using (await AcquireFileLockAsync(Path.Combine(folder, ".download.lock"), cancellationToken))
            {
                installed = FindInstalled(fetcher);
                if (installed == null)
                {
                    _logger.LogInformation("Email2Pdf: downloading Chrome headless shell {BuildId} to {Folder}", Chrome.DefaultBuildId, folder);
                    installed = await fetcher.DownloadAsync().WaitAsync(cancellationToken);
                }
            }

            return installed.GetExecutablePath();
        }

        private static InstalledBrowser? FindInstalled(BrowserFetcher fetcher) =>
            fetcher.GetInstalledBrowsers().FirstOrDefault(b =>
                b.Browser == SupportedBrowser.ChromeHeadlessShell &&
                b.BuildId == Chrome.DefaultBuildId &&
                File.Exists(b.GetExecutablePath()));

        private static async Task<IDisposable> AcquireFileLockAsync(string path, CancellationToken cancellationToken)
        {
            DateTime giveUp = DateTime.UtcNow.AddMinutes(10);
            while (true)
            {
                try
                {
                    return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException) when (DateTime.UtcNow < giveUp)
                {
                    await Task.Delay(500, cancellationToken);
                }
            }
        }

        private static string Inches(double value) => FormattableString.Invariant($"{value}in");

        private static async Task CloseQuietlyAsync(IBrowser browser)
        {
            try { await browser.CloseAsync(); } catch { /* already gone */ }
            try { await browser.DisposeAsync(); } catch { /* already gone */ }
        }

        public async ValueTask DisposeAsync()
        {
            await _browserLock.WaitAsync();
            try
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_browser != null)
                {
                    await CloseQuietlyAsync(_browser);
                    _browser = null;
                }
            }
            finally
            {
                _browserLock.Release();
            }
        }

        public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
