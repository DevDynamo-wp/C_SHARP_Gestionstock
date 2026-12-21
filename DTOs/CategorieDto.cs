namespace GestionProduits.DTOs;

public class CategorieDto
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int NombreProduits { get; set; }
}