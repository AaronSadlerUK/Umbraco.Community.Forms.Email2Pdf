using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Umbraco.Community.Forms.Email2Pdf.Rendering;
using Umbraco.Community.Forms.Email2Pdf.Workflows;
using Xunit;

namespace Umbraco.Community.Forms.Email2Pdf.Tests
{
    public class SubjectAndSenderTests
    {
        [Theory]
        [InlineData("<p>Careers</p>", "Careers")]
        [InlineData("Account Executive <span>(On-Site, Dubai, UAE)</span>", "Account Executive (On-Site, Dubai, UAE)")]
        [InlineData("Fish &amp; Chips\n\n  form", "Fish & Chips form")]
        [InlineData(null, "")]
        public void Subject_is_plain_text(string? subject, string expected) =>
            Assert.Equal(expected, PdfAttachingWorkflowEmailService.ToPlainText(subject));

        [Theory]
        [InlineData("careers@example.com;", "careers@example.com")]
        [InlineData(" a@example.com , b@example.com", "a@example.com")]
        [InlineData("a@example.com", "a@example.com")]
        [InlineData(null, null)]
        public void Sender_is_first_address(string? sender, string? expected) =>
            Assert.Equal(expected, PdfAttachingWorkflowEmailService.FirstAddress(sender));
    }

    public class ChromeRendererTests
    {
        [Fact]
        public async Task Renders_html_to_a_pdf()
        {
            await using var renderer = new ChromeHtmlToPdfRenderer(
                NullLogger<ChromeHtmlToPdfRenderer>.Instance,
                Options.Create(new Email2PdfOptions()),
                new StubLifetime());

            await using Stream pdf = await renderer.RenderAsync(
                "<html><body style='font-family:Arial'><h1>Form results</h1><p>Name: Test</p></body></html>");

            using var reader = new StreamReader(pdf, Encoding.Latin1);
            string content = await reader.ReadToEndAsync();

            Assert.StartsWith("%PDF-", content);
            Assert.Contains("/MediaBox [0 0 595", content); // A4 width in points
            Assert.Equal(1, CountPages(content));

            string? output = Environment.GetEnvironmentVariable("EMAIL2PDF_TEST_OUTPUT");
            if (!string.IsNullOrEmpty(output))
            {
                string html = Environment.GetEnvironmentVariable("EMAIL2PDF_TEST_HTML") is { Length: > 0 } file ? await File.ReadAllTextAsync(file) : "<h1>Test</h1>";
                await using Stream sample = await renderer.RenderAsync(html);
                await using FileStream target = File.Create(output);
                await sample.CopyToAsync(target);
            }
        }

        private static int CountPages(string pdf) =>
            System.Text.RegularExpressions.Regex.Matches(pdf, @"/Type\s*/Page[^s]").Count;

        private sealed class StubLifetime : IHostApplicationLifetime
        {
            public CancellationToken ApplicationStarted => CancellationToken.None;
            public CancellationToken ApplicationStopping => CancellationToken.None;
            public CancellationToken ApplicationStopped => CancellationToken.None;
            public void StopApplication() { }
        }
    }
}
