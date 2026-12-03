using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Templates;
using Umbraco.Cms.Core.Web;
using Umbraco.Community.Forms.Email2Pdf.Rendering;
using Umbraco.Forms.Core.Providers;
using Umbraco.Forms.Core.Providers.WorkflowTypes;
using Umbraco.Forms.Core.Services;

namespace Umbraco.Community.Forms.Email2Pdf.Workflows
{
    /// <summary>
    /// Umbraco Forms' built-in "Send email with template (Razor)" workflow, with a PDF copy of the email attached.
    /// All settings and behaviour come from the built-in workflow; only the email service it sends through is wrapped.
    /// </summary>
    public class SendEmailWithPdf : SendRazorEmail
    {
        public SendEmailWithPdf(
            IHostingEnvironment hostingEnvironment,
            IOptions<GlobalSettings> globalSettings,
            IHttpContextAccessor httpContextAccessor,
            IFieldTypeStorage fieldTypeStorage,
            IFormService formService,
            IUmbracoContextAccessor umbracoContextAccessor,
            IPageService pageService,
            IWorkflowEmailService workflowEmailService,
            MediaFileManager mediaFileManager,
            FileSystems fileSystems,
            IPublishedUrlProvider publishedUrlProvider,
            ILogger<SendRazorEmail> logger,
            IPlaceholderParsingService placeholderParsingService,
            IPrevalueSourceService prevalueSourceService,
            IFieldPreValueSourceTypeService fieldPreValueSourceTypeService,
            HtmlLocalLinkParser htmlLocalLinkParser,
            EmailTemplateCollection emailTemplateCollection,
            IHtmlToPdfRenderer pdfRenderer,
            IShortStringHelper shortStringHelper,
            IOptions<Email2PdfOptions> options,
            ILogger<SendEmailWithPdf> pdfLogger)
            : base(
                hostingEnvironment,
                globalSettings,
                httpContextAccessor,
                fieldTypeStorage,
                formService,
                umbracoContextAccessor,
                pageService,
                new PdfAttachingWorkflowEmailService(workflowEmailService, pdfRenderer, shortStringHelper, options.Value, pdfLogger),
                mediaFileManager,
                fileSystems,
                publishedUrlProvider,
                logger,
                placeholderParsingService,
                prevalueSourceService,
                fieldPreValueSourceTypeService,
                htmlLocalLinkParser,
                emailTemplateCollection)
        {
            Id = options.Value.WorkflowId;
            Name = "Send email with template (Razor) and PDF";
            Alias = "email2PdfSendEmailWithPdf";
            Description = "Sends an email using a Razor template, with a PDF copy of the email attached.";
        }
    }
}
