namespace testpdf.Models;

public class Facture
{
    public string Numero { get; set; } = "";
    public DateTime Date { get; set; }
    public string Client { get; set; } = "";
    public string Adresse { get; set; } = "";
    public List<Rayon> Rayons { get; set; } = new();
    public decimal Total => Rayons.Sum(r => r.SousTotal);
}
