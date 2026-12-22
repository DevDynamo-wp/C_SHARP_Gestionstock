namespace GestionProduits.DTOs;

public class VenteDto
{
    public int Id {get; set;}
    public string Reference {get; set;} = string.Empty;
    public DateOnly DateVente {get; set;}
    public int NbreProduit {get; set;}
    public decimal TotalVente {get; set;}
    public List<LigneVenteDto> Lignes { get; set; } = new();
}