using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionProduits.Controllers;

public class LignesVenteController : Controller
{
    private readonly ILigneVenteService _service;
    private readonly IProduitService _produitService;

    public LignesVenteController(ILigneVenteService service, IProduitService produitService)
    {
        _service = service;
        _produitService = produitService;
    }

    private async Task ChargerProduitsAsync()
    {
        var produits = await _produitService.ObtenirToutesAsync();
        ViewBag.Produits = new SelectList(produits, "Id", "Nom");
    }

    private IActionResult RetourVente(int venteId) =>
        RedirectToAction("Details", "Ventes", new { id = venteId });

    public async Task<IActionResult> Create(int venteId)
    {
        await ChargerProduitsAsync();
        return View(new CreerLigneVenteDto { VenteId = venteId, Quantite = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreerLigneVenteDto dto)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _service.CreerAsync(dto);
                return RetourVente(dto.VenteId);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await ChargerProduitsAsync();
        return View(dto);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ligne = await _service.ObtenirParIdAsync(id);
        if (ligne is null) return NotFound();

        await ChargerProduitsAsync();
        return View(new ModifierLigneVenteDto
        {
            Id = ligne.Id,
            VenteId = ligne.VenteId,
            ProduitId = ligne.ProduitId,
            Quantite = ligne.Quantite
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierLigneVenteDto dto)
    {
        if (ModelState.IsValid)
        {
            try
            {
                return await _service.ModifierAsync(dto)
                    ? RetourVente(dto.VenteId)
                    : NotFound();
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await ChargerProduitsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int venteId)
    {
        try
        {
            if (!await _service.SupprimerAsync(id)) return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["Erreur"] = ex.Message;
        }

        return RetourVente(venteId);
    }
}