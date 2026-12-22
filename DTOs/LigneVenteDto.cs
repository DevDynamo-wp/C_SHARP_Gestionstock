namespace GestionProduits.DTOs;

public class LigneVenteDto
{
    public int Id {get; set;}
    public string Reference {get; set;} = string.Empty;
    public decimal PrixUnitaire {get; set;}
    public int Quantite { get; set; }
    public int VenteId {get; set;}
    public int ProduitId {get; set;}
    public string NomProduit { get; set; } = string.Empty;

}