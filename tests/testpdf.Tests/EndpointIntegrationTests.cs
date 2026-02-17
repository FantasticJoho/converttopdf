using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using testpdf.Models;

namespace testpdf.Tests;

public class EndpointIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public EndpointIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    private static FactureRequest CreateValidRequest()
    {
        return new FactureRequest
        {
            Numero = "FAC-2026-001",
            Client = "Acme Corp",
            Adresse = "42 avenue des Champs",
            Date = new DateTime(2026, 2, 17),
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

    // =============================================
    // POST /generatepdf
    // =============================================

    [Fact]
    public async Task GeneratePdf_WithValidRequest_ShouldReturnPdf()
    {
        var request = CreateValidRequest();

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 0);
        // PDF header
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'D', bytes[2]);
        Assert.Equal((byte)'F', bytes[3]);
    }

    [Fact]
    public async Task GeneratePdf_WithEmptyBody_ShouldReturn400()
    {
        var response = await _client.PostAsJsonAsync("/generatepdf", new { });

        // Expect either 400 or 422 (validation problem)
        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task GeneratePdf_WithMissingClient_ShouldReturnValidationError()
    {
        var request = CreateValidRequest();
        request.Client = "";

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task GeneratePdf_WithNoRayons_ShouldReturnValidationError()
    {
        var request = CreateValidRequest();
        request.Rayons = new List<RayonRequest>();

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task GeneratePdf_WithZeroQuantite_ShouldReturnValidationError()
    {
        var request = CreateValidRequest();
        request.Rayons[0].Lignes[0].Quantite = 0;

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422, got {(int)response.StatusCode}");
    }

    // =============================================
    // Multi-page (many items)
    // =============================================

    [Fact]
    public async Task GeneratePdf_WithManyItems_ShouldReturnMultiPagePdf()
    {
        var lignes = Enumerable.Range(1, 40)
            .Select(i => new LigneFactureRequest
            {
                Produit = $"Produit {i}",
                Quantite = i,
                PrixUnitaire = 1.00m + (i * 0.10m)
            })
            .ToList();

        var request = new FactureRequest
        {
            Numero = "FAC-MULTI-001",
            Client = "Big Client",
            Adresse = "1 rue du Commerce",
            Date = new DateTime(2026, 2, 17),
            Rayons = new List<RayonRequest>
            {
                new() { Nom = "Grand Rayon", Lignes = lignes }
            }
        };

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 0);
    }

    // =============================================
    // Special characters
    // =============================================

    [Fact]
    public async Task GeneratePdf_WithSpecialCharacters_ShouldSucceed()
    {
        var request = new FactureRequest
        {
            Numero = "FAC-2026-002",
            Client = "Société L'Épée & Fils",
            Adresse = "3 rue <des> \"Tests\"",
            Date = new DateTime(2026, 2, 17),
            Rayons = new List<RayonRequest>
            {
                new()
                {
                    Nom = "Fruits & Légumes",
                    Lignes = new List<LigneFactureRequest>
                    {
                        new() { Produit = "Crème brûlée", Quantite = 2, PrixUnitaire = 5.50m }
                    }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/generatepdf", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
