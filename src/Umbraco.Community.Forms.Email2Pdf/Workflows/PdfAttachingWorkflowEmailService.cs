using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models.Email;
using Umbraco.Cms.Core.Strings;
using Umbraco.Community.Forms.Email2Pdf.Rendering;
using Umbraco.Extensions;
using Umbraco.Forms.Core.Services;

namespace Umbraco.Community.Forms.Email2Pdf.Workflows
{
    /// <summary>
    /// Wraps Umbraco Forms' email service for the <see cref="SendEmailWithPdf"/> workflow only: renders the finished
    /// email body to a PDF and attaches it. If the PDF can't be rendered the email is still sent, without it.
    /// </summary>
    public sealed partial class PdfAttachingWorkflowEmailService : IWorkflowEmailService
    {
        private readonly IWorkflowEmailService _inner;
        private readonly IHtmlToPdfRenderer _renderer;
        private readonly IShortStringHelper _shortStringHelper;
        private readonly Email2PdfOptions _options;
        private readonly ILogger _logger;

        public PdfAttachingWorkflowEmailService(IWorkflowEmailService inner, IHtmlToPdfRenderer renderer,
            IShortStringHelper shortStringHelper, Email2PdfOptions options, ILogger logger)
        {
            _inner = inner;
            _renderer = renderer;
            _shortStringHelper = shortStringHelper;
            _options = options;
            _logger = logger;
        }

        public async Task SendEmailAsync(SendEmailArgs args)
        {
            // Subjects built from rich text placeholders (e.g. a page title) can contain HTML.
            args.Subject = ToPlainText(args.Subject);

            // Editors sometimes enter the sender as "name@example.com;" - the mail sender accepts a single address.
            args.SenderEmail = FirstAddress(args.SenderEmail)!;

            if (!string.IsNullOrWhiteSpace(args.Body))
            {
                try
                {
                    Stream pdf = await _renderer.RenderAsync(args.Body);
                    string name = args.Subject.ToSafeFileName(_shortStringHelper);
                    var attachment = new EmailMessageAttachment(pdf, $"{(string.IsNullOrWhiteSpace(name) ? _options.DefaultFileName : name)}.pdf");
                    args.Attachments = (args.Attachments ?? []).Append(attachment).ToList();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Email2Pdf: could not render the PDF for email '{Subject}'; sending it without the PDF", args.Subject);
                }
            }

            await _inner.SendEmailAsync(args);
        }

        internal static string ToPlainText(string? value) =>
            Whitespace().Replace(WebUtility.HtmlDecode(Tags().Replace(value ?? string.Empty, " ")), " ").Trim();

        internal static string? FirstAddress(string? value) =>
            value?.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? value;

        [GeneratedRegex("<[^>]*>")]
        private static partial Regex Tags();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();
    }
}
