namespace Umbraco.Community.Forms.Email2Pdf
{
    /// <summary>
    /// Settings, bound from the <c>Email2Pdf</c> section of appsettings.json. The defaults give an A4 PDF
    /// that looks like the email as rendered on screen.
    /// </summary>
    public class Email2PdfOptions
    {
        public const string SectionName = "Email2Pdf";

        /// <summary>The ID of the workflow type that Umbraco Forms stores against each workflow.</summary>
        public static readonly Guid DefaultWorkflowId = new("66aed75e-6a71-41a5-96a1-2ac99cb79963");

        /// <summary>
        /// The workflow type ID. Only change this to take over workflows created with another workflow type
        /// (for example a custom "email with PDF" workflow you are replacing) without editing every form.
        /// </summary>
        public Guid WorkflowId { get; set; } = DefaultWorkflowId;

        /// <summary>Paper width in inches (A4 = 8.27).</summary>
        public double PaperWidth { get; set; } = 8.27;

        /// <summary>Paper height in inches (A4 = 11.69).</summary>
        public double PaperHeight { get; set; } = 11.69;

        /// <summary>Top margin in inches.</summary>
        public double MarginTop { get; set; } = 0.98;

        /// <summary>Bottom margin in inches.</summary>
        public double MarginBottom { get; set; } = 0.98;

        /// <summary>
        /// Left margin in inches. With A4 and 1.02" side margins the page content is just under 600 CSS px wide,
        /// so email templates' mobile (max-width: 600px) styles apply, as they do in most PDF renderers.
        /// </summary>
        public double MarginLeft { get; set; } = 1.02;

        /// <summary>Right margin in inches.</summary>
        public double MarginRight { get; set; } = 1.02;

        /// <summary>The CSS media type to render with: "screen" (how the email looks) or "print".</summary>
        public string CssMediaType { get; set; } = "screen";

        /// <summary>Print CSS background colours and images.</summary>
        public bool PrintBackground { get; set; } = true;

        /// <summary>How many PDFs may render at once.</summary>
        public int MaxConcurrentRenders { get; set; } = 2;

        /// <summary>How long a single PDF may take before it is abandoned (the email is then sent without it).</summary>
        public int RenderTimeoutSeconds { get; set; } = 60;

        /// <summary>The PDF file name when the email has no subject.</summary>
        public string DefaultFileName { get; set; } = "form";

        /// <summary>
        /// The Chrome or Chromium executable to use. When empty, Chrome headless shell is downloaded
        /// to <see cref="ChromeDownloadPath"/> on first use.
        /// </summary>
        public string? ChromeExecutablePath { get; set; }

        /// <summary>Where Chrome headless shell is downloaded to. Defaults to a folder in the system temp folder.</summary>
        public string? ChromeDownloadPath { get; set; }

        /// <summary>Extra Chrome command-line switches, e.g. "--single-process" for restricted hosts.</summary>
        public string[] ChromeArgs { get; set; } = [];

        /// <summary>
        /// Download (if needed) and start Chrome in the background when the site starts, so the first
        /// form submission doesn't wait for it.
        /// </summary>
        public bool StartChromeOnStartup { get; set; } = true;
    }
}
