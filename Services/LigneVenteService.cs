using GestionProduits.Data;
using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using GestionProduits.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Services;

public class LigneVenteService : ILigneVenteService
{
    private readonly AppDbContext _context;

    public LigneVenteService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<LigneVenteDto>> ObtenirToutesAsync()
    {
        return await _context.LigneVentes
            .AsNoTracking()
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
            .ToListAsync();
    }

    public async Task<LigneVenteDto?> ObtenirParIdAsync(int id)
    {
        return await _context.LigneVentes
            .AsNoTracking()
            .Where(l => l.Id == id)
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
            .FirstOrDefaultAsync();
    }

    public async Task CreerAsync(CreerLigneVenteDto dto)
    {
        var vente = await ChargerVenteAsync(dto.VenteId)
            ?? throw new InvalidOperationException("Vente introuvable.");
        var produit = await _context.Produits.FindAsync(dto.ProduitId)
            ?? throw new InvalidOperationException("Produit introuvable.");

        RetirerDuStock(produit, dto.Quantite);

        // Numéro suivant = plus grand numéro existant + 1
        var numero = vente.LignesVente
            .Select(l => int.TryParse(l.Reference.Split("-L").Last(), out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        vente.LignesVente.Add(new LigneVente
        {
            Reference = $"{vente.Reference}-L{numero}",
            ProduitId = produit.Id,
            PrixUnitaire = produit.Prix,
            Quantite = dto.Quantite
        });

        Recalculer(vente);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ModifierAsync(ModifierLigneVenteDto dto)
    {
        var ligne = await _context.LigneVentes
            .Include(l => l.produit)
            .FirstOrDefaultAsync(l => l.Id == dto.Id);
        if (ligne is null) return false;

        var vente = (await ChargerVenteAsync(ligne.VenteId))!;
        var produit = await _context.Produits.FindAsync(dto.ProduitId)
            ?? throw new InvalidOperationException("Produit introuvable.");

        ligne.produit!.QuantiteStock += ligne.Quantite; // annule l'ancienne sortie
        RetirerDuStock(produit, dto.Quantite);          // applique la nouvelle

        // Le prix ne change que si on change de produit
        if (ligne.ProduitId != produit.Id)
        {
            ligne.produit = produit;
            ligne.PrixUnitaire = produit.Prix;
        }
        ligne.Quantite = dto.Quantite;

        Recalculer(vente);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SupprimerAsync(int id)
    {
        var ligne = await _context.LigneVentes
            .Include(l => l.produit)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (ligne is null) return false;

        var vente = (await ChargerVenteAsync(ligne.VenteId))!;

        if (vente.LignesVente.Count == 1)
            throw new InvalidOperationException(
                "Impossible de retirer la dernière ligne : supprimez la vente.");

        ligne.produit!.QuantiteStock += ligne.Quantite;
        _context.LigneVentes.Remove(ligne);
        vente.LignesVente.Remove(ligne);

        Recalculer(vente);
        await _context.SaveChangesAsync();
        return true;
    }

    private Task<Vente?> ChargerVenteAsync(int id) =>
        _context.Ventes
            .Include(v => v.LignesVente)
            .FirstOrDefaultAsync(v => v.Id == id);

    private static void RetirerDuStock(Produit produit, int quantite)
    {
        if (produit.QuantiteStock < quantite)
            throw new InvalidOperationException($"Stock insuffisant pour {produit.Nom}.");

        produit.QuantiteStock -= quantite;
    }

    private static void Recalculer(Vente vente)
    {
        vente.NbreProduit = vente.LignesVente.Sum(l => l.Quantite);
        vente.TotalVente = vente.LignesVente.Sum(l => l.PrixUnitaire * l.Quantite);
    }
}