using GestionProduits.DTOs;

namespace GestionProduits.Interfaces;

public interface IProduitService
{
    Task<List<ProduitDto>> ObtenirToutesAsync();

    Task<ProduitDto?> ObtenirParIdAsync(int id);

    Task CreerAsync(CreerProduitDto dto);

    Task<bool> ModifierAsync(ModifierProduitDto dto);

    Task<bool> SupprimerAsync(int id);
}