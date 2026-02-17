namespace testpdf.Services;

public interface IPdfGeneratorService
{
    byte[] GenerateFromSvg(List<string> svgPages);
}
