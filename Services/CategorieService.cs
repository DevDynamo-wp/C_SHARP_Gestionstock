using GestionProduits.Data;
using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using GestionProduits.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Services;

public class CategorieService : ICategorieService
{
    private readonly AppDbContext _context;

    public CategorieService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<CategorieDto>> ObtenirToutesAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Nom)
            .Select(c => new CategorieDto
            {
                Id = c.Id,
                Nom = c.Nom,
                Description = c.Description,
                NombreProduits = c.Produits.Count
            })
            .ToListAsync();
    }

    public async Task<CategorieDto?> ObtenirParIdAsync(int id)
    {
        return await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategorieDto
            {
                Id = c.Id,
                Nom = c.Nom,
                Description = c.Description,
                NombreProduits = c.Produits.Count
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreerAsync(CreerCategorieDto dto)
    {
        var categorie = new Categorie
        {
            Nom = dto.Nom,
            Description = dto.Description
        };

        _context.Categories.Add(categorie);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ModifierAsync(ModifierCategorieDto dto)
    {
        var categorie = await _context.Categories.FindAsync(dto.Id);

        if (categorie is null)
        {
            return false;
        }

        categorie.Nom = dto.Nom;
        categorie.Description = dto.Description;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SupprimerAsync(int id)
    {
        var categorie = await _context.Categories.FindAsync(id);

        if (categorie is null)
        {
            return false;
        }

        _context.Categories.Remove(categorie);
        await _context.SaveChangesAsync();
        return true;
    }
}