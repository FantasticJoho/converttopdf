using System.Collections.Concurrent;
using System.Security;
using System.Text;
using testpdf.Models;

namespace testpdf.Services;

public class SvgTemplateService : ISvgTemplateService
{
    private readonly ConcurrentDictionary<string, string> _templateCache = new();
    private readonly string _templatesPath;
    private readonly ILogger<SvgTemplateService> _logger;

    public SvgTemplateService(ILogger<SvgTemplateService> logger)
    {
        _templatesPath = Path.Combine(AppContext.BaseDirectory, "Templates");
        _logger = logger;
    }

    public string LoadTemplate(string templateName)
    {
        return _templateCache.GetOrAdd(templateName, name =>
        {
            var path = Path.Combine(_templatesPath, name);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Template SVG introuvable : {name}");

            _logger.LogInformation("Chargement du template SVG : {TemplateName}", name);
            return File.ReadAllText(path);
        });
    }

    public List<string> BuildSvgPages(Facture facture)
    {
        var svgTemplate = LoadTemplate("facture-page.svg");
        return PaginateContent(facture, svgTemplate);
    }

    // =========================================================================
    // Private helpers
    // =========================================================================

    internal static string GenerateLignesSvg(List<Rayon> rayons)
    {
        var sb = new StringBuilder();
        float y = 0;

        foreach (var rayon in rayons)
        {
            sb.AppendLine($@"<text x=""50"" y=""{y}"" class=""section-title"">{Escape(rayon.Nom)}</text>");
            y += 22;

            sb.AppendLine($@"<text x=""50"" y=""{y}"" class=""col-header"">Produit</text>");
            sb.AppendLine($@"<text x=""300"" y=""{y}"" class=""col-header"">Qté</text>");
            sb.AppendLine($@"<text x=""380"" y=""{y}"" class=""col-header"">P.U.</text>");
            sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""col-header"" text-anchor=""end"">Total</text>");
            y += 5;
            sb.AppendLine($@"<line x1=""50"" y1=""{y}"" x2=""530"" y2=""{y}"" stroke=""#ddd"" stroke-width=""1""/>");
            y += 18;

            foreach (var ligne in rayon.Lignes)
            {
                sb.AppendLine($@"<text x=""50"" y=""{y}"" class=""value"">{Escape(ligne.Produit)}</text>");
                sb.AppendLine($@"<text x=""300"" y=""{y}"" class=""value"">{ligne.Quantite}</text>");
                sb.AppendLine($@"<text x=""380"" y=""{y}"" class=""value"">{ligne.PrixUnitaire:0.00} &#x20AC;</text>");
                sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""value"" text-anchor=""end"">{ligne.Total:0.00} &#x20AC;</text>");
                y += 20;
            }

            y += 5;
            sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""subtotal"" text-anchor=""end"">Sous-total : {rayon.SousTotal:0.00} &#x20AC;</text>");
            y += 30;
        }

        return sb.ToString();
    }

    internal static List<string> PaginateContent(Facture facture, string svgTemplate)
    {
        const float pageContentHeight = 680f;
        const float firstPageExtraOffset = 80f;
        const float lineHeight = 20f;
        const float sectionHeaderHeight = 50f;
        const float sectionFooterHeight = 35f;

        var pages = new List<string>();
        var currentPageContent = new StringBuilder();
        float currentY = 0;
        bool isFirstPage = true;
        float availableHeight = pageContentHeight - firstPageExtraOffset;

        // Infos client sur la première page
        currentPageContent.AppendLine($@"<text x=""50"" y=""0"" class=""label"">Client : </text>");
        currentPageContent.AppendLine($@"<text x=""50"" y=""20"" class=""value"" font-weight=""bold"" font-size=""14"">{Escape(facture.Client)}</text>");
        currentPageContent.AppendLine($@"<text x=""50"" y=""40"" class=""value"">{Escape(facture.Adresse)}</text>");
        currentPageContent.AppendLine($@"<line x1=""50"" y1=""55"" x2=""545"" y2=""55"" stroke=""#1565C0"" stroke-width=""2""/>");
        currentY = 80;

        foreach (var rayon in facture.Rayons)
        {
            float sectionHeight = sectionHeaderHeight
                + (rayon.Lignes.Count * lineHeight)
                + sectionFooterHeight;

            if (currentY + sectionHeight > availableHeight)
            {
                pages.Add(FinalizePage(svgTemplate, currentPageContent.ToString(), facture,
                    isFirstPage, pages.Count + 1));
                currentPageContent.Clear();
                currentY = 0;
                isFirstPage = false;
                availableHeight = pageContentHeight;
            }

            AppendSectionHeader(currentPageContent, rayon.Nom, ref currentY);

            foreach (var ligne in rayon.Lignes)
            {
                if (currentY + lineHeight > availableHeight)
                {
                    pages.Add(FinalizePage(svgTemplate, currentPageContent.ToString(), facture,
                        isFirstPage, pages.Count + 1));
                    currentPageContent.Clear();
                    currentY = 0;
                    isFirstPage = false;
                    availableHeight = pageContentHeight;

                    AppendSectionHeader(currentPageContent, $"{rayon.Nom} (suite)", ref currentY);
                }

                currentPageContent.AppendLine($@"<text x=""50"" y=""{currentY}"" class=""value"">{Escape(ligne.Produit)}</text>");
                currentPageContent.AppendLine($@"<text x=""300"" y=""{currentY}"" class=""value"">{ligne.Quantite}</text>");
                currentPageContent.AppendLine($@"<text x=""380"" y=""{currentY}"" class=""value"">{ligne.PrixUnitaire:0.00} &#x20AC;</text>");
                currentPageContent.AppendLine($@"<text x=""520"" y=""{currentY}"" class=""value"" text-anchor=""end"">{ligne.Total:0.00} &#x20AC;</text>");
                currentY += lineHeight;
            }

            currentY += 5;
            currentPageContent.AppendLine($@"<text x=""520"" y=""{currentY}"" class=""subtotal"" text-anchor=""end"">Sous-total : {rayon.SousTotal:0.00} &#x20AC;</text>");
            currentY += 30;
        }

        // Total sur la dernière page
        AppendTotals(currentPageContent, facture, ref currentY);

        pages.Add(FinalizePage(svgTemplate, currentPageContent.ToString(), facture,
            isFirstPage, pages.Count + 1));

        int totalPages = pages.Count;
        for (int i = 0; i < pages.Count; i++)
            pages[i] = pages[i].Replace("{{TOTAL_PAGES}}", totalPages.ToString());

        return pages;
    }

    private static void AppendSectionHeader(StringBuilder sb, string nom, ref float y)
    {
        sb.AppendLine($@"<text x=""50"" y=""{y}"" class=""section-title"">{Escape(nom)}</text>");
        y += 22;
        sb.AppendLine($@"<text x=""50"" y=""{y}"" class=""col-header"">Produit</text>");
        sb.AppendLine($@"<text x=""300"" y=""{y}"" class=""col-header"">Qté</text>");
        sb.AppendLine($@"<text x=""380"" y=""{y}"" class=""col-header"">P.U.</text>");
        sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""col-header"" text-anchor=""end"">Total</text>");
        y += 5;
        sb.AppendLine($@"<line x1=""50"" y1=""{y}"" x2=""530"" y2=""{y}"" stroke=""#ddd"" stroke-width=""1""/>");
        y += 18;
    }

    private static void AppendTotals(StringBuilder sb, Facture facture, ref float y)
    {
        y += 10;
        sb.AppendLine($@"<line x1=""350"" y1=""{y}"" x2=""530"" y2=""{y}"" stroke=""#333"" stroke-width=""2""/>");
        y += 20;
        sb.AppendLine($@"<text x=""350"" y=""{y}"" class=""label"">Sous-total HT :</text>");
        sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""value"" text-anchor=""end"">{facture.Total:0.00} &#x20AC;</text>");
        y += 20;
        sb.AppendLine($@"<text x=""350"" y=""{y}"" class=""label"">TVA (20%) :</text>");
        sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""value"" text-anchor=""end"">{facture.Total * 0.20m:0.00} &#x20AC;</text>");
        y += 25;
        sb.AppendLine($@"<text x=""350"" y=""{y}"" class=""total-label"">TOTAL TTC :</text>");
        sb.AppendLine($@"<text x=""520"" y=""{y}"" class=""total-label"" text-anchor=""end"">{facture.Total * 1.20m:0.00} &#x20AC;</text>");
    }

    private static string FinalizePage(string template, string content, Facture facture,
        bool isFirstPage, int pageNum)
    {
        float contentYOffset = isFirstPage ? 80f : 70f;

        return template
            .Replace("{{NUMERO}}", Escape(facture.Numero))
            .Replace("{{DATE}}", Escape(facture.Date.ToString("dd/MM/yyyy")))
            .Replace("{{ENTREPRISE}}", "MonEntreprise SAS")
            .Replace("{{CONTENT_Y_OFFSET}}", contentYOffset.ToString())
            .Replace("{{CONTENT}}", content)
            .Replace("{{PAGE}}", pageNum.ToString());
    }

    internal static string Escape(string input)
    {
        return SecurityElement.Escape(input) ?? input;
    }

    internal static string FormatMoney(decimal value)
    {
        return $"{value:0.00} &#x20AC;";
    }
}
