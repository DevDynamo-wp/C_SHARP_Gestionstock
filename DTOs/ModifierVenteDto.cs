using System.ComponentModel.DataAnnotations;

namespace GestionProduits.DTOs;

public class ModifierVenteDto
{
    public int Id { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date de la vente")]
    public DateOnly DateVente { get; set; }
}