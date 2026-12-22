namespace GestionProduits.Models;

public class Produit
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Prix { get; set; }

    public int QuantiteStock { get; set; }

    public DateOnly DateCreation { get; set; }

    // Clé étrangère vers la table Categories
    public int CategorieId { get; set; }

    // Propriété de navigation : la catégorie de ce produit
    public Categorie? Categorie { get; set; }
}