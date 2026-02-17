using System.ComponentModel.DataAnnotations;

namespace testpdf.Models;

public class FactureRequest : IValidatableObject
{
    [Required(ErrorMessage = "Le numéro de facture est requis.")]
    [StringLength(50, ErrorMessage = "Le numéro de facture ne peut pas dépasser 50 caractères.")]
    public string Numero { get; set; } = "";

    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Le nom du client est requis.")]
    [StringLength(200, ErrorMessage = "Le nom du client ne peut pas dépasser 200 caractères.")]
    public string Client { get; set; } = "";

    [StringLength(500, ErrorMessage = "L'adresse ne peut pas dépasser 500 caractères.")]
    public string Adresse { get; set; } = "";

    [Required(ErrorMessage = "Au moins un rayon est requis.")]
    [MinLength(1, ErrorMessage = "Au moins un rayon est requis.")]
    [MaxLength(100, ErrorMessage = "Le nombre de rayons ne peut pas dépasser 100.")]
    public List<RayonRequest> Rayons { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var rayon in Rayons)
        {
            if (string.IsNullOrWhiteSpace(rayon.Nom))
                yield return new ValidationResult("Le nom du rayon est requis.",
                    new[] { nameof(Rayons) });

            if (rayon.Lignes == null || rayon.Lignes.Count == 0)
                yield return new ValidationResult($"Le rayon '{rayon.Nom}' doit contenir au moins une ligne.",
                    new[] { nameof(Rayons) });

            if (rayon.Lignes != null)
            {
                foreach (var ligne in rayon.Lignes)
                {
                    if (string.IsNullOrWhiteSpace(ligne.Produit))
                        yield return new ValidationResult("Le nom du produit est requis.",
                            new[] { nameof(Rayons) });

                    if (ligne.Quantite <= 0)
                        yield return new ValidationResult(
                            $"La quantité de '{ligne.Produit}' doit être supérieure à 0.",
                            new[] { nameof(Rayons) });

                    if (ligne.PrixUnitaire < 0)
                        yield return new ValidationResult(
                            $"Le prix unitaire de '{ligne.Produit}' ne peut pas être négatif.",
                            new[] { nameof(Rayons) });
                }
            }
        }
    }

    public Facture ToFacture()
    {
        return new Facture
        {
            Numero = Numero,
            Date = Date ?? DateTime.UtcNow,
            Client = Client,
            Adresse = Adresse,
            Rayons = Rayons.Select(r => new Rayon(
                r.Nom,
                r.Lignes.Select(l => new LigneFacture(l.Produit, l.Quantite, l.PrixUnitaire)).ToList()
            )).ToList()
        };
    }
}

public class RayonRequest
{
    [Required(ErrorMessage = "Le nom du rayon est requis.")]
    [StringLength(100, ErrorMessage = "Le nom du rayon ne peut pas dépasser 100 caractères.")]
    public string Nom { get; set; } = "";

    [Required]
    [MinLength(1, ErrorMessage = "Au moins une ligne est requise par rayon.")]
    [MaxLength(500, ErrorMessage = "Le nombre de lignes par rayon ne peut pas dépasser 500.")]
    public List<LigneFactureRequest> Lignes { get; set; } = new();
}

public class LigneFactureRequest
{
    [Required(ErrorMessage = "Le nom du produit est requis.")]
    [StringLength(200, ErrorMessage = "Le nom du produit ne peut pas dépasser 200 caractères.")]
    public string Produit { get; set; } = "";

    [Range(1, 99999, ErrorMessage = "La quantité doit être entre 1 et 99999.")]
    public int Quantite { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Le prix unitaire doit être entre 0 et 999999.99.")]
    public decimal PrixUnitaire { get; set; }
}
