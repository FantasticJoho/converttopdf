using Svg.Skia;
using SkiaSharp;

namespace testpdf.Services;

public class PdfGeneratorService : IPdfGeneratorService
{
    private readonly ILogger<PdfGeneratorService> _logger;

    public PdfGeneratorService(ILogger<PdfGeneratorService> logger)
    {
        _logger = logger;
    }

    public byte[] GenerateFromSvg(List<string> svgPages)
    {
        _logger.LogDebug("Génération PDF multi-pages ({PageCount} pages)", svgPages.Count);

        using var stream = new MemoryStream();
        using (var document = SKDocument.CreatePdf(stream))
        {
            int pageIndex = 0;
            foreach (var svgContent in svgPages)
            {
                pageIndex++;
                using var svg = new SKSvg();
                svg.FromSvg(svgContent);

                if (svg.Picture == null)
                {
                    _logger.LogWarning("La page {PageIndex} contient un SVG invalide, ignorée", pageIndex);
                    continue;
                }

                var bounds = svg.Picture.CullRect;
                var canvas = document.BeginPage(bounds.Width, bounds.Height);
                canvas.DrawPicture(svg.Picture);
                document.EndPage();
            }
            document.Close();
        }

        _logger.LogInformation("PDF multi-pages généré ({PageCount} pages, {Size} octets)",
            svgPages.Count, stream.Length);
        return stream.ToArray();
    }
}
