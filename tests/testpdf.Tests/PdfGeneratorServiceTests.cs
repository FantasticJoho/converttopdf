using testpdf.Services;

namespace testpdf.Tests;

public class PdfGeneratorServiceTests
{
    private readonly PdfGeneratorService _service;

    public PdfGeneratorServiceTests()
    {
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<PdfGeneratorService>.Instance;
        _service = new PdfGeneratorService(logger);
    }

    [Fact]
    public void GenerateFromSvg_WithValidSvg_ShouldReturnPdfBytes()
    {
        var svg = @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""100"" height=""100"">
            <rect width=""100"" height=""100"" fill=""white""/>
            <text x=""10"" y=""50"">Test</text>
        </svg>";

        var result = _service.GenerateFromSvg(new List<string> { svg });

        Assert.NotNull(result);
        Assert.True(result.Length > 0);
        // PDF files start with %PDF
        Assert.Equal((byte)'%', result[0]);
        Assert.Equal((byte)'P', result[1]);
        Assert.Equal((byte)'D', result[2]);
        Assert.Equal((byte)'F', result[3]);
    }

    [Fact]
    public void GenerateFromSvg_WithInvalidSvg_ShouldThrow()
    {
        var invalidSvg = "not valid svg at all";

        Assert.ThrowsAny<Exception>(() => _service.GenerateFromSvg(new List<string> { invalidSvg }));
    }

    [Fact]
    public void GenerateFromSvg_WithMultiplePages_ShouldReturnPdfBytes()
    {
        var svgPages = new List<string>
        {
            @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""100"" height=""100"">
                <rect width=""100"" height=""100"" fill=""white""/>
                <text x=""10"" y=""50"">Page 1</text>
            </svg>",
            @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""100"" height=""100"">
                <rect width=""100"" height=""100"" fill=""white""/>
                <text x=""10"" y=""50"">Page 2</text>
            </svg>"
        };

        var result = _service.GenerateFromSvg(svgPages);

        Assert.NotNull(result);
        Assert.True(result.Length > 0);
        Assert.Equal((byte)'%', result[0]);
        Assert.Equal((byte)'P', result[1]);
    }

    [Fact]
    public void GenerateFromSvg_WithEmptyList_ShouldReturnEmptyArray()
    {
        var result = _service.GenerateFromSvg(new List<string>());

        Assert.NotNull(result);
        // SKDocument with no pages produces empty output
        Assert.Equal(0, result.Length);
    }

    [Fact]
    public void GenerateFromSvg_WithSpecialCharacters_ShouldNotThrow()
    {
        var svg = @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""200"" height=""100"">
            <text x=""10"" y=""50"">Prix: 12.50 &#x20AC;</text>
            <text x=""10"" y=""70"">Fruits &amp; L&#xE9;gumes</text>
        </svg>";

        var result = _service.GenerateFromSvg(new List<string> { svg });

        Assert.NotNull(result);
        Assert.True(result.Length > 0);
    }
}
