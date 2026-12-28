namespace GestionProduits.DTOs;

public class ProduitDto
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Prix { get; set; }

    public int QuantiteStock { get; set; }

    public int SeuilAlerte { get; set; }

    public int CategorieId { get; set; }

    public DateOnly DateCreation { get; set; }
}