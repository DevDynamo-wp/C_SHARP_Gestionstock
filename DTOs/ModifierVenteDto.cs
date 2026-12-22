using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierVenteDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "La réference est obligatoire.")]
    [StringLength(100, ErrorMessage = "La réference ne doit pas dépasser 100 caractères.")]
    [Display(Name = "Reference")]
    public string Reference { get; set; } = string.Empty;

    [Required(ErrorMessage = "Une vente doit contenir au moins un produit.")]
    [MinLength(1, ErrorMessage = "Sélectionnez au moins un produit.")]
    public List<ModifierLigneVenteDto> Lignes { get; set; } = new();

    [DataType(DataType.Date)]
    [Display(Name = "Date de création")]
    public DateOnly DateCreation { get; set; }


}
