using GestionProduits.Data;
using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using GestionProduits.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Services;

public class VenteService : IVenteService
{
    private readonly AppDbContext _context;

    public VenteService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<VenteDto>> ObtenirToutesAsync()
    {
        return await _context.Ventes
            .AsNoTracking()                      // lecture seule
            .OrderByDescending(v => v.DateVente) // les plus récentes d'abord
            .Select(v => new VenteDto
            {
                Id = v.Id,
                Reference = v.Reference,
                DateVente = v.DateVente,
                NbreProduit = v.NbreProduit,
                TotalVente = v.TotalVente
            })
            .ToListAsync();
    }

    public async Task<VenteDto?> ObtenirParIdAsync(int id)
    {
        return await _context.Ventes
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VenteDto
            {
                Id = v.Id,
                Reference = v.Reference,
                DateVente = v.DateVente,
                NbreProduit = v.NbreProduit,
                TotalVente = v.TotalVente,
                Lignes = v.LignesVente
                    .OrderBy(l => l.Id)
                    .Select(l => new LigneVenteDto
                    {
                        Id = l.Id,
                        Reference = l.Reference,
                        VenteId = l.VenteId,
                        ProduitId = l.ProduitId,
                        NomProduit = l.produit!.Nom,
                        PrixUnitaire = l.PrixUnitaire,
                        Quantite = l.Quantite
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreerAsync(CreerVenteDto dto)
    {
        // Charge en une fois les produits demandés
        var ids = dto.Lignes.Select(l => l.ProduitId).Distinct().ToList();
        var produits = await _context.Produits
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var vente = new Vente
        {
            Reference = $"VTE-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
            DateVente = dto.DateVente
        };

        foreach (var ligne in dto.Lignes)
        {
            if (!produits.TryGetValue(ligne.ProduitId, out var produit))
                throw new InvalidOperationException("Produit introuvable.");

            if (produit.QuantiteStock < ligne.Quantite)
                throw new InvalidOperationException($"Stock insuffisant pour {produit.Nom}.");

            produit.QuantiteStock -= ligne.Quantite;

            vente.LignesVente.Add(new LigneVente
            {
                Reference = $"{vente.Reference}-L{vente.LignesVente.Count + 1}",
                ProduitId = produit.Id,
                PrixUnitaire = produit.Prix, // prix lu en base, pas envoyé par le formulaire
                Quantite = ligne.Quantite
            });
        }

        vente.NbreProduit = vente.LignesVente.Sum(l => l.Quantite);
        vente.TotalVente = vente.LignesVente.Sum(l => l.PrixUnitaire * l.Quantite);

        _context.Ventes.Add(vente);
        await _context.SaveChangesAsync(); // vente, lignes et stocks : une seule transaction
    }

    public async Task<bool> ModifierAsync(ModifierVenteDto dto)
    {
        var vente = await _context.Ventes.FindAsync(dto.Id);
        if (vente is null) return false;

        vente.DateVente = dto.DateVente;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SupprimerAsync(int id)
    {
        var vente = await _context.Ventes
            .Include(v => v.LignesVente)
            .ThenInclude(l => l.produit)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vente is null) return false;

        // Restitue le stock
        foreach (var ligne in vente.LignesVente)
            ligne.produit!.QuantiteStock += ligne.Quantite;

        // Les lignes d'abord, à cause de DeleteBehavior.Restrict
        _context.LigneVentes.RemoveRange(vente.LignesVente);
        _context.Ventes.Remove(vente);
        await _context.SaveChangesAsync();
        return true;
    }
}