namespace GestionProduits.Models;

public class Categorie
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Propriété de navigation : les produits de cette catégorie
    public List<Produit> Produits { get; set; } = new();
}