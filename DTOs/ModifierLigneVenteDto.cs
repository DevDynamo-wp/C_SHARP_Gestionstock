using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierLigneVenteDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le produit est obligatoire.")]
    [Display(Name = "Produit")]
    public int ProduitId { get; set; }

    [Required(ErrorMessage = "La quantité est obligatoire.")]
    [Range(1, int.MaxValue, ErrorMessage = "La quantité doit être d'au moins 1.")]
    [Display(Name = "Quantité en stock")]
    public int Quantite { get; set; }

}