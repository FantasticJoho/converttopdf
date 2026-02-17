namespace testpdf.Models;

public record LigneFacture(string Produit, int Quantite, decimal PrixUnitaire)
{
    public decimal Total => Quantite * PrixUnitaire;
}
