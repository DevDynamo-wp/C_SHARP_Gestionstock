using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierProduitDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La description ne doit pas dépasser 500 caractères.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0.01, 999999999.99, ErrorMessage = "Le prix doit être supérieur à 0.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Prix")]
    public decimal Prix { get; set; }

    [Required(ErrorMessage = "La quantité en stock est obligatoire.")]
    [Range(0, int.MaxValue, ErrorMessage = "La quantité en stock ne peut pas être négative.")]
    [Display(Name = "Quantité en stock")]
    public int QuantiteStock { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Date de création")]
    public DateTime DateCreation { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une catégorie.")]
    [Display(Name = "Catégorie")]
    public int CategorieId { get; set; }
}