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
            .AsNoTracking()
            .OrderBy(v => v.DateVente)
            .Select(v => new VenteDto
            {
                Id = v.Id,
                Reference = v.Reference,
                DateVente = v.DateVente,
                TotalVente = v.TotalVente,
                NbreProduit = v.NbreProduit
                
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
                TotalVente = v.TotalVente,
                NbreProduit = v.NbreProduit
            })
            .FirstOrDefaultAsync();
    }

    public async Task<Vente> CreerVenteAsync(CreerVenteDto dto)
    {
        // 1. Récupérer les produits concernés depuis la base pour avoir leurs vrais prix et stocks
        var produitIds = dto.Lignes.Select(l => l.ProduitId).Distinct().ToList();
        var produitsDb = await _context.Produits
            .Where(p => produitIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        // 2. Initialiser la vente avec les valeurs générées/calculées
        var vente = new Vente
        {
            Reference = $"VTE-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
            DateVente = DateOnly.FromDateTime(DateTime.Now)
        };

        // 3. Construire chaque LigneVente
        foreach (var ligneDto in dto.Lignes)
        {
            if (!produitsDb.TryGetValue(ligneDto.ProduitId, out var produit))
                throw new Exception($"Produit introuvable (ID: {ligneDto.ProduitId}).");

            if (produit.QuantiteStock < ligneDto.Quantite)
                throw new Exception($"Stock insuffisant pour {produit.Nom}.");

            // Décrémenter le stock du produit
            produit.QuantiteStock -= ligneDto.Quantite;

            var ligneVente = new LigneVente
            {
                Reference = $"{vente.Reference}-L{vente.LignesVente.Count + 1}",
                //VenteId = vente.Id,
                ProduitId = produit.Id,
                PrixUnitaire = produit.Prix, // Prix récupéré de la table Vente, pas du DTO !
                Quantite = ligneDto.Quantite
            };

            vente.LignesVente.Add(ligneVente);
        }

        // 4. Calculer les totaux de la vente
        vente.NbreProduit = vente.LignesVente.Sum(l => l.Quantite);
        vente.TotalVente = vente.LignesVente.Sum(l => l.PrixUnitaire * l.Quantite);

        // 5. Sauvegarder (EF Core enregistrera Vente et ses LignesVente en une seule transaction)
        _context.Ventes.Add(vente);
        await _context.SaveChangesAsync();

        return vente;
    }

    
}