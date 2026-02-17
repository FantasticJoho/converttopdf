using testpdf.Models;
using testpdf.Services;

namespace testpdf.Tests;

public class SvgTemplateServiceTests
{
    [Fact]
    public void Escape_ShouldEscapeAmpersand()
    {
        var result = SvgTemplateService.Escape("Fruits & Légumes");
        Assert.Equal("Fruits &amp; Légumes", result);
    }

    [Fact]
    public void Escape_ShouldEscapeAngleBrackets()
    {
        var result = SvgTemplateService.Escape("<script>alert('xss')</script>");
        Assert.Equal("&lt;script&gt;alert(&apos;xss&apos;)&lt;/script&gt;", result);
    }

    [Fact]
    public void Escape_ShouldEscapeQuotes()
    {
        var result = SvgTemplateService.Escape("value=\"test\"");
        Assert.Equal("value=&quot;test&quot;", result);
    }

    [Fact]
    public void Escape_ShouldHandleEmptyString()
    {
        var result = SvgTemplateService.Escape("");
        Assert.Equal("", result);
    }

    [Fact]
    public void Escape_ShouldHandleStringWithNoSpecialChars()
    {
        var result = SvgTemplateService.Escape("Hello World");
        Assert.Equal("Hello World", result);
    }

    [Fact]
    public void FormatMoney_ShouldFormatWithEuroEntity()
    {
        var result = SvgTemplateService.FormatMoney(1250.50m);
        Assert.Contains("1250", result);
        Assert.Contains("50", result);
        Assert.Contains("&#x20AC;", result);
    }

    [Fact]
    public void FormatMoney_ShouldFormatZero()
    {
        var result = SvgTemplateService.FormatMoney(0m);
        Assert.Contains("0", result);
        Assert.Contains("&#x20AC;", result);
    }

    [Fact]
    public void GenerateLignesSvg_ShouldContainRayonName()
    {
        var rayons = new List<Rayon>
        {
            new("Fruits", new List<LigneFacture>
            {
                new("Pommes", 3, 2.50m),
            })
        };

        var result = SvgTemplateService.GenerateLignesSvg(rayons);

        Assert.Contains("Fruits", result);
        Assert.Contains("Pommes", result);
        Assert.Contains("2", result);
        Assert.Contains("50", result);
    }

    [Fact]
    public void GenerateLignesSvg_ShouldEscapeSpecialCharsInRayonName()
    {
        var rayons = new List<Rayon>
        {
            new("Fruits & Légumes", new List<LigneFacture>
            {
                new("Pommes", 1, 1.00m),
            })
        };

        var result = SvgTemplateService.GenerateLignesSvg(rayons);

        Assert.Contains("Fruits &amp; Légumes", result);
        Assert.DoesNotContain("Fruits & Légumes", result);
    }

    [Fact]
    public void GenerateLignesSvg_ShouldContainSubtotal()
    {
        var rayons = new List<Rayon>
        {
            new("Fruits", new List<LigneFacture>
            {
                new("Pommes", 3, 2.50m), // 7.50
            })
        };

        var result = SvgTemplateService.GenerateLignesSvg(rayons);

        Assert.Contains("7", result);
        Assert.Contains("50", result);
        Assert.Contains("Sous-total", result);
    }

    [Fact]
    public void GenerateLignesSvg_WithEmptyRayons_ShouldReturnEmpty()
    {
        var result = SvgTemplateService.GenerateLignesSvg(new List<Rayon>());
        Assert.Equal("", result);
    }

    [Fact]
    public void GenerateLignesSvg_WithMultipleRayons_ShouldContainAll()
    {
        var rayons = new List<Rayon>
        {
            new("Fruits", new List<LigneFacture>
            {
                new("Pommes", 3, 2.50m),
            }),
            new("Boulangerie", new List<LigneFacture>
            {
                new("Baguette", 2, 1.10m),
            })
        };

        var result = SvgTemplateService.GenerateLignesSvg(rayons);

        Assert.Contains("Fruits", result);
        Assert.Contains("Boulangerie", result);
        Assert.Contains("Pommes", result);
        Assert.Contains("Baguette", result);
    }

    [Fact]
    public void GenerateLignesSvg_ShouldProduceValidSvgElements()
    {
        var rayons = new List<Rayon>
        {
            new("Test", new List<LigneFacture>
            {
                new("Produit", 1, 1.00m),
            })
        };

        var result = SvgTemplateService.GenerateLignesSvg(rayons);

        Assert.Contains("<text", result);
        Assert.Contains("</text>", result);
        Assert.Contains("<line", result);
    }

    [Fact]
    public void PaginateContent_WithFewItems_ShouldReturnOnePage()
    {
        var facture = new Facture
        {
            Numero = "FAC-001",
            Date = DateTime.Now,
            Client = "Test",
            Adresse = "123 Rue",
            Rayons = new List<Rayon>
            {
                new("Fruits", new List<LigneFacture>
                {
                    new("Pommes", 1, 1.00m),
                    new("Bananes", 2, 1.50m),
                })
            }
        };

        var template = CreateMinimalPageTemplate();
        var pages = SvgTemplateService.PaginateContent(facture, template);

        Assert.Single(pages);
    }

    [Fact]
    public void PaginateContent_WithManyItems_ShouldReturnMultiplePages()
    {
        var lignes = Enumerable.Range(1, 50)
            .Select(i => new LigneFacture($"Produit {i}", 1, 1.00m))
            .ToList();

        var facture = new Facture
        {
            Numero = "FAC-001",
            Date = DateTime.Now,
            Client = "Test",
            Adresse = "123 Rue",
            Rayons = new List<Rayon> { new("Grand Rayon", lignes) }
        };

        var template = CreateMinimalPageTemplate();
        var pages = SvgTemplateService.PaginateContent(facture, template);

        Assert.True(pages.Count > 1, $"Expected multiple pages, got {pages.Count}");
    }

    [Fact]
    public void PaginateContent_ShouldContainPageNumbers()
    {
        var lignes = Enumerable.Range(1, 50)
            .Select(i => new LigneFacture($"Produit {i}", 1, 1.00m))
            .ToList();

        var facture = new Facture
        {
            Numero = "FAC-001",
            Date = DateTime.Now,
            Client = "Test",
            Adresse = "123 Rue",
            Rayons = new List<Rayon> { new("Rayon", lignes) }
        };

        var template = CreateMinimalPageTemplate();
        var pages = SvgTemplateService.PaginateContent(facture, template);

        // First page should have page 1
        Assert.Contains("Page 1", pages[0]);
        // Last page should have correct total
        Assert.Contains($"/ {pages.Count}", pages.Last());
    }

    [Fact]
    public void PaginateContent_ContinuedSection_ShouldShowSuite()
    {
        // Use 200 items to guarantee mid-section page break
        var lignes = Enumerable.Range(1, 200)
            .Select(i => new LigneFacture($"Produit {i}", 1, 1.00m))
            .ToList();

        var facture = new Facture
        {
            Numero = "FAC-001",
            Date = DateTime.Now,
            Client = "Test",
            Adresse = "123 Rue",
            Rayons = new List<Rayon> { new("MonRayon", lignes) }
        };

        var template = CreateMinimalPageTemplate();
        var pages = SvgTemplateService.PaginateContent(facture, template);

        Assert.True(pages.Count > 1, $"Expected multiple pages, got {pages.Count}");
        // At least one subsequent page should contain '(suite)'
        Assert.True(pages.Skip(1).Any(p => p.Contains("(suite)")),
            "Expected at least one page to contain '(suite)'");
    }

    [Fact]
    public void PaginateContent_LastPage_ShouldContainTotal()
    {
        var facture = new Facture
        {
            Numero = "FAC-001",
            Date = DateTime.Now,
            Client = "Test",
            Adresse = "123 Rue",
            Rayons = new List<Rayon>
            {
                new("Fruits", new List<LigneFacture>
                {
                    new("Pommes", 3, 2.50m), // 7.50
                })
            }
        };

        var template = CreateMinimalPageTemplate();
        var pages = SvgTemplateService.PaginateContent(facture, template);

        Assert.Contains("TOTAL TTC", pages.Last());
        // Check the subtotal value is present (locale-independent)
        Assert.Contains("7", pages.Last());
        Assert.Contains("50", pages.Last());
    }

    private static string CreateMinimalPageTemplate()
    {
        return @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""595"" height=""842"" viewBox=""0 0 595 842"">
  <rect width=""595"" height=""842"" fill=""white""/>
  <text x=""50"" y=""40"">FACTURE {{NUMERO}} - {{DATE}}</text>
  <text x=""400"" y=""40"">{{ENTREPRISE}}</text>
  <g transform=""translate(0, {{CONTENT_Y_OFFSET}})"">
    {{CONTENT}}
  </g>
  <text x=""545"" y=""828"">Page {{PAGE}} / {{TOTAL_PAGES}}</text>
</svg>";
    }
}
