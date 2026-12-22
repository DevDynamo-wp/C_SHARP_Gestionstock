using GestionProduits.DTOs;
namespace GestionProduits.Interfaces;

public interface IVenteService
{
    Task<List<VenteDto>> ObtenirToutesAsync();
    Task<VenteDto?> ObtenirParIdAsync(int id);
    Task CreerAsync(CreerVenteDto dto);

    Task<bool> ModifierAsync(ModifierVenteDto dto);

    Task<bool> SupprimerAsync(int id);
}