using GestionProduits.DTOs;
namespace GestionProduits.Interfaces;

public interface ILigneVenteService
{
    Task<List<LigneVenteDto>> ObtenirToutesAsync();
    Task<LigneVenteDto?> ObtenirParIdAsync(int id);
    Task CreerAsync(CreerLigneVenteDto dto);

    Task<bool> ModifierAsync(ModifierLigneVenteDto dto);

    Task<bool> SupprimerAsync(int id);
}