using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class CreerVenteDto
{
    //référence générer dans le service
    //public string Reference { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date de la vente")]
    public DateOnly DateVente { get; set; }

    [MinLength(1, ErrorMessage = "Une vente doit contenir au moins un produit.")]
    public List<CreerLigneVenteDto> Lignes { get; set; } = new();


}
