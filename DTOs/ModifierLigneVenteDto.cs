using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierLigneVenteDto
{
    public int Id { get; set; }

    public int VenteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Le produit est obligatoire.")]
    [Display(Name = "Produit")]
    public int ProduitId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La quantité doit être d'au moins 1.")]
    [Display(Name = "Quantité")]
    public int Quantite { get; set; }
}