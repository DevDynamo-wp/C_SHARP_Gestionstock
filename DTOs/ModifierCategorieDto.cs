using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierCategorieDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La description ne doit pas dépasser 500 caractères.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}