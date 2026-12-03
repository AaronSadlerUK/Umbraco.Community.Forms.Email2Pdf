namespace Umbraco.Community.Forms.Email2Pdf.Rendering
{
    /// <summary>Renders an HTML document to a PDF. Replace the registration to use a different renderer.</summary>
    public interface IHtmlToPdfRenderer
    {
        /// <summary>Renders <paramref name="html"/> to a PDF. The returned stream is positioned at the start.</summary>
        Task<Stream> RenderAsync(string html, CancellationToken cancellationToken = default);
    }
}
