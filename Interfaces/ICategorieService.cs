using GestionProduits.DTOs;

namespace GestionProduits.Interfaces;

public interface ICategorieService
{
    Task<List<CategorieDto>> ObtenirToutesAsync();

    Task<CategorieDto?> ObtenirParIdAsync(int id);

    Task CreerAsync(CreerCategorieDto dto);

    Task<bool> ModifierAsync(ModifierCategorieDto dto);

    Task<bool> SupprimerAsync(int id);
}