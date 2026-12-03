using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Community.Forms.Email2Pdf.Rendering;
using Umbraco.Community.Forms.Email2Pdf.Workflows;
using Umbraco.Forms.Core.Providers.Extensions;

namespace Umbraco.Community.Forms.Email2Pdf.Composing
{
    public class Email2PdfComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<Email2PdfOptions>(builder.Config.GetSection(Email2PdfOptions.SectionName));
            builder.Services.TryAddSingleton<IHtmlToPdfRenderer, ChromeHtmlToPdfRenderer>();
            builder.Services.AddHostedService<ChromeWarmUp>();
            builder.FormsWorkflows().Add<SendEmailWithPdf>();
        }
    }
}
