using CefSharp;
using CefSharp.OffScreen;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Umbraco.Community.Forms.Email2Pdf.Rendering
{
    /// <summary>
    /// Renders HTML to PDF with the Chromium Embedded Framework (via CefSharp).
    /// Registered as a singleton: Chromium starts on first use and shuts down with the application.
    /// </summary>
    public sealed class CefHtmlToPdfRenderer : IHtmlToPdfRenderer, IDisposable
    {
        private readonly ILogger<CefHtmlToPdfRenderer> _logger;
        private readonly Email2PdfOptions _options;
        private readonly SemaphoreSlim _renderLimit;
        private readonly object _startLock = new();
        private readonly ManualResetEventSlim _shutdownRequested = new(false);
        private TaskCompletionSource? _started;
        private Thread? _cefThread;

        public CefHtmlToPdfRenderer(ILogger<CefHtmlToPdfRenderer> logger, IOptions<Email2PdfOptions> options, IHostApplicationLifetime lifetime)
        {
            _logger = logger;
            _options = options.Value;
            int concurrency = Math.Max(1, _options.MaxConcurrentRenders);
            _renderLimit = new SemaphoreSlim(concurrency, concurrency);
            lifetime.ApplicationStopping.Register(Dispose);
        }

        public async Task<Stream> RenderAsync(string html, CancellationToken cancellationToken = default)
        {
            await EnsureStartedAsync().WaitAsync(cancellationToken);
            await _renderLimit.WaitAsync(cancellationToken);

            string file = Path.Combine(Path.GetTempPath(), $"email2pdf-{Guid.NewGuid():N}.pdf");
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.RenderTimeoutSeconds)));

                using var browser = new ChromiumWebBrowser(new CefSharp.Web.HtmlString(html));
                await browser.WaitForInitialLoadAsync().WaitAsync(timeout.Token);

                if (!string.IsNullOrWhiteSpace(_options.CssMediaType))
                {
                    using var devTools = browser.GetDevToolsClient();
                    await devTools.Emulation.SetEmulatedMediaAsync(_options.CssMediaType).WaitAsync(timeout.Token);
                }

                var settings = new PdfPrintSettings
                {
                    PaperWidth = _options.PaperWidth,
                    PaperHeight = _options.PaperHeight,
                    MarginType = CefPdfPrintMarginType.Custom,
                    MarginTop = _options.MarginTop,
                    MarginBottom = _options.MarginBottom,
                    MarginLeft = _options.MarginLeft,
                    MarginRight = _options.MarginRight,
                    PrintBackground = _options.PrintBackground,
                };

                if (!await browser.PrintToPdfAsync(file, settings).WaitAsync(timeout.Token))
                {
                    throw new InvalidOperationException("Chromium failed to print the PDF.");
                }

                return new MemoryStream(await File.ReadAllBytesAsync(file, cancellationToken));
            }
            finally
            {
                _renderLimit.Release();
                try { File.Delete(file); } catch (IOException) { }
            }
        }

        private Task EnsureStartedAsync()
        {
            lock (_startLock)
            {
                if (_started != null)
                {
                    return _started.Task;
                }

                _started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

                // CEF must be initialised and shut down on the same thread, so one thread owns it for the app's lifetime.
                _cefThread = new Thread(RunCef) { IsBackground = true, Name = "Email2Pdf Chromium" };
                _cefThread.Start(_started);
                return _started.Task;
            }
        }

        private void RunCef(object? state)
        {
            var started = (TaskCompletionSource)state!;
            try
            {
                string root = Path.Combine(Path.GetTempPath(), "email2pdf-cef");
                var settings = new CefSettings
                {
                    RootCachePath = root,
                    CachePath = Path.Combine(root, "cache"),
                    LogFile = Path.Combine(root, "cef.log"),
                    LogSeverity = LogSeverity.Warning,
                    WindowlessRenderingEnabled = true,
                    PersistSessionCookies = false,
                };
                settings.CefCommandLineArgs.Add("disable-gpu");
                settings.CefCommandLineArgs.Add("disable-gpu-compositing");
                settings.CefCommandLineArgs.Add("no-sandbox");
                settings.CefCommandLineArgs.Add("disable-extensions");

                if (!Cef.Initialize(settings, performDependencyCheck: true, browserProcessHandler: null))
                {
                    throw new InvalidOperationException("Cef.Initialize returned false.");
                }

                _logger.LogInformation("Email2Pdf: Chromium started (CEF {CefVersion})", Cef.CefVersion);
                started.TrySetResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email2Pdf: could not start Chromium");
                started.TrySetException(ex);
                lock (_startLock) { _started = null; }
                return;
            }

            _shutdownRequested.Wait();
            Cef.Shutdown();
        }

        public void Dispose()
        {
            _shutdownRequested.Set();
            _cefThread?.Join(TimeSpan.FromSeconds(10));
        }
    }
}
