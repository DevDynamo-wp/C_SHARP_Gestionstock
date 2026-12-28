using GestionProduits.Data;
using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using GestionProduits.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Services;

public class ProduitService : IProduitService
{
    private readonly AppDbContext _context;

    public ProduitService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<ProduitDto>> ObtenirToutesAsync()
    {
        return await _context.Produits
            .AsNoTracking()
            .OrderBy(p => p.Nom)
            .Select(p => new ProduitDto
            {
                Id = p.Id,
                Nom = p.Nom,
                CategorieId = p.CategorieId,
                Description = p.Description,
                Prix = p.Prix,
                QuantiteStock = p.QuantiteStock,
                SeuilAlerte = p.SeuilAlerte,
                DateCreation = p.DateCreation
                
            })
            .ToListAsync();
    }

    public async Task<ProduitDto?> ObtenirParIdAsync(int id)
    {
        return await _context.Produits
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProduitDto
            {
                Id = p.Id,
                Nom = p.Nom,
                CategorieId = p.CategorieId,
                Description = p.Description,
                Prix = p.Prix,
                QuantiteStock = p.QuantiteStock,
                SeuilAlerte = p.SeuilAlerte,
                DateCreation = p.DateCreation
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreerAsync(CreerProduitDto dto)
    {
        var produit = new Produit
        {
                Nom = dto.Nom,
                CategorieId = dto.CategorieId,
                Description = dto.Description,
                Prix = dto.Prix,
                QuantiteStock = dto.QuantiteStock,
                SeuilAlerte = dto.SeuilAlerte,
                DateCreation = dto.DateCreation
        };

        _context.Produits.Add(produit);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ModifierAsync(ModifierProduitDto dto)
    {
        var produit = await _context.Produits.FindAsync(dto.Id);

        if (produit is null)
        {
            return false;
        }

        produit.Nom = dto.Nom;
        produit.CategorieId = dto.CategorieId;
        produit.Description = dto.Description;
        produit.Prix = dto.Prix;
        produit.QuantiteStock = dto.QuantiteStock;
        produit.SeuilAlerte = dto.SeuilAlerte;
        produit.DateCreation = dto.DateCreation;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SupprimerAsync(int id)
    {
        var produit = await _context.Produits.FindAsync(id);

        if (produit is null)
        {
            return false;
        }

        _context.Produits.Remove(produit);
        await _context.SaveChangesAsync();
        return true;
    }
}