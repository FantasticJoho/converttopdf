namespace testpdf.Models;

public record Rayon(string Nom, List<LigneFacture> Lignes)
{
    public decimal SousTotal => Lignes.Sum(l => l.Total);
}
