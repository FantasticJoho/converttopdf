using testpdf.Models;

namespace testpdf.Services;

public interface ISvgTemplateService
{
    string LoadTemplate(string templateName);
    List<string> BuildSvgPages(Facture facture);
}
