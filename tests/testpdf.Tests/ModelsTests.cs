using testpdf.Models;

namespace testpdf.Tests;

public class ModelsTests
{
    [Fact]
    public void LigneFacture_Total_ShouldMultiplyQuantiteByPrix()
    {
        var ligne = new LigneFacture("Pommes", 3, 2.50m);
        Assert.Equal(7.50m, ligne.Total);
    }

    [Fact]
    public void LigneFacture_Total_WithZeroQuantite_ShouldBeZero()
    {
        var ligne = new LigneFacture("Pommes", 0, 2.50m);
        Assert.Equal(0m, ligne.Total);
    }

    [Fact]
    public void Rayon_SousTotal_ShouldSumAllLignes()
    {
        var rayon = new Rayon("Fruits", new List<LigneFacture>
        {
            new("Pommes", 3, 2.50m),   // 7.50
            new("Bananes", 2, 1.80m),  // 3.60
        });

        Assert.Equal(11.10m, rayon.SousTotal);
    }

    [Fact]
    public void Rayon_SousTotal_WithEmptyLignes_ShouldBeZero()
    {
        var rayon = new Rayon("Vide", new List<LigneFacture>());
        Assert.Equal(0m, rayon.SousTotal);
    }

    [Fact]
    public void Facture_Total_ShouldSumAllRayons()
    {
        var facture = new Facture
        {
            Numero = "FAC-001",
            Client = "Test",
            Rayons = new List<Rayon>
            {
                new("Fruits", new List<LigneFacture>
                {
                    new("Pommes", 3, 2.50m), // 7.50
                }),
                new("Boulangerie", new List<LigneFacture>
                {
                    new("Baguette", 2, 1.10m), // 2.20
                }),
            }
        };

        Assert.Equal(9.70m, facture.Total);
    }

    [Fact]
    public void Facture_Total_WithNoRayons_ShouldBeZero()
    {
        var facture = new Facture { Numero = "FAC-001", Client = "Test" };
        Assert.Equal(0m, facture.Total);
    }
}
