using System.ComponentModel.DataAnnotations;
using testpdf.Models;

namespace testpdf.Tests;

public class FactureRequestValidationTests
{
    private static List<ValidationResult> ValidateRequest(FactureRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, true);
        return results;
    }

    private static FactureRequest CreateValidRequest()
    {
        return new FactureRequest
        {
            Numero = "FAC-2026-001",
            Client = "Acme Corp",
            Adresse = "42 avenue des Champs-Élysées",
            Rayons = new List<RayonRequest>
            {
                new()
                {
                    Nom = "Fruits",
                    Lignes = new List<LigneFactureRequest>
                    {
                        new() { Produit = "Pommes", Quantite = 3, PrixUnitaire = 2.50m }
                    }
                }
            }
        };
    }

    [Fact]
    public void ValidRequest_ShouldPassValidation()
    {
        var request = CreateValidRequest();
        var results = ValidateRequest(request);
        Assert.Empty(results);
    }

    [Fact]
    public void MissingNumero_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Numero = "";

        var results = ValidateRequest(request);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(FactureRequest.Numero)));
    }

    [Fact]
    public void MissingClient_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Client = "";

        var results = ValidateRequest(request);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(FactureRequest.Client)));
    }

    [Fact]
    public void EmptyRayons_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Rayons = new List<RayonRequest>();

        var results = ValidateRequest(request);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(FactureRequest.Rayons)));
    }

    [Fact]
    public void RayonWithEmptyNom_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Rayons[0].Nom = "";

        var results = ValidateRequest(request);
        Assert.NotEmpty(results);
    }

    [Fact]
    public void RayonWithNoLignes_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Rayons[0].Lignes = new List<LigneFactureRequest>();

        var results = ValidateRequest(request);
        Assert.NotEmpty(results);
    }

    [Fact]
    public void LigneWithZeroQuantite_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Rayons[0].Lignes[0].Quantite = 0;

        var results = ValidateRequest(request);
        Assert.NotEmpty(results);
    }

    [Fact]
    public void LigneWithNegativePrix_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Rayons[0].Lignes[0].PrixUnitaire = -1;

        var results = ValidateRequest(request);
        Assert.NotEmpty(results);
    }

    [Fact]
    public void NumeroTooLong_ShouldFailValidation()
    {
        var request = CreateValidRequest();
        request.Numero = new string('X', 51);

        var results = ValidateRequest(request);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(FactureRequest.Numero)));
    }

    [Fact]
    public void ToFacture_ShouldMapCorrectly()
    {
        var request = CreateValidRequest();
        request.Date = new DateTime(2026, 2, 17);

        var facture = request.ToFacture();

        Assert.Equal("FAC-2026-001", facture.Numero);
        Assert.Equal("Acme Corp", facture.Client);
        Assert.Equal("42 avenue des Champs-Élysées", facture.Adresse);
        Assert.Equal(new DateTime(2026, 2, 17), facture.Date);
        Assert.Single(facture.Rayons);
        Assert.Equal("Fruits", facture.Rayons[0].Nom);
        Assert.Single(facture.Rayons[0].Lignes);
        Assert.Equal("Pommes", facture.Rayons[0].Lignes[0].Produit);
    }

    [Fact]
    public void ToFacture_WithNoDate_ShouldUseUtcNow()
    {
        var request = CreateValidRequest();
        request.Date = null;

        var before = DateTime.UtcNow;
        var facture = request.ToFacture();
        var after = DateTime.UtcNow;

        Assert.InRange(facture.Date, before, after);
    }
}
