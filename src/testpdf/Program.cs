using System.ComponentModel.DataAnnotations;
using testpdf.Models;
using testpdf.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ISvgTemplateService, SvgTemplateService>();
builder.Services.AddSingleton<IPdfGeneratorService, PdfGeneratorService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// =============================================
// ENDPOINT GÉNÉRATION PDF
// =============================================
app.MapPost("/generatepdf", (FactureRequest request,
    ISvgTemplateService svgService,
    IPdfGeneratorService pdfService,
    ILogger<Program> logger) =>
{
    var validationResults = new List<ValidationResult>();
    if (!Validator.TryValidateObject(request, new ValidationContext(request), validationResults, true))
    {
        logger.LogWarning("Validation échouée : {Errors}",
            string.Join(", ", validationResults.Select(r => r.ErrorMessage)));
        return Results.ValidationProblem(
            validationResults.GroupBy(r => r.MemberNames.FirstOrDefault() ?? "")
                .ToDictionary(g => g.Key, g => g.Select(r => r.ErrorMessage!).ToArray()));
    }

    try
    {
        var facture = request.ToFacture();
        var svgPages = svgService.BuildSvgPages(facture);
        var pdfBytes = pdfService.GenerateFromSvg(svgPages);

        logger.LogInformation("PDF généré pour facture {Numero} ({PageCount} pages)",
            facture.Numero, svgPages.Count);
        return Results.File(pdfBytes, "application/pdf", $"facture-{facture.Numero}.pdf");
    }
    catch (FileNotFoundException ex)
    {
        logger.LogError(ex, "Template SVG introuvable");
        return Results.Problem("Template SVG introuvable.", statusCode: 500);
    }
    catch (InvalidOperationException ex)
    {
        logger.LogError(ex, "Erreur de génération SVG/PDF");
        return Results.Problem("Erreur lors de la génération du PDF.", statusCode: 500);
    }
})
.WithName("GeneratePdf")
.WithOpenApi()
.Produces(200, contentType: "application/pdf")
.ProducesValidationProblem();

app.Run();

// Nécessaire pour les tests d'intégration
public partial class Program { }
