namespace GestionProduits.Models;

public class Produit
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Prix { get; set; }

    public int QuantiteStock { get; set; }

    public DateOnly DateCreation { get; set; }

    public int SeuilAlerte { get; set; }     // alerte quand le stock atteint ce niveau
    public bool AlerteEnvoyee { get; set; }  // évite de signaler deux fois

    // Clé étrangère vers la table Categories
    public int CategorieId { get; set; }

    // Propriété de navigation : la catégorie de ce produit
    public Categorie? Categorie { get; set; }
}