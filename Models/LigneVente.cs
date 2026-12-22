namespace GestionProduits.Models;

public class LigneVente
{
    public int Id {get; set;}
    public string Reference {get; set;} = string.Empty;
    public decimal PrixUnitaire {get; set;}
    public int Quantite { get; set; }
    public int VenteId {get; set;}
    public Vente? vente {get; set;}
    public int ProduitId {get; set;}
    public Produit? produit {get; set;}

}