using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionProduits.Controllers;

public class VentesController : Controller
{
    private readonly IVenteService _service;
    private readonly IProduitService _produitService;

    public VentesController(IVenteService service, IProduitService produitService)
    {
        _service = service;
        _produitService = produitService;
    }

    private async Task ChargerProduitsAsync()
    {
        var produits = await _produitService.ObtenirToutesAsync();
        ViewBag.Produits = new SelectList(produits, "Id", "Nom");
    }

    public async Task<IActionResult> Index() =>
        View(await _service.ObtenirToutesAsync());

    public async Task<IActionResult> Details(int id)
    {
        var vente = await _service.ObtenirParIdAsync(id);
        return vente is null ? NotFound() : View(vente);
    }

    public async Task<IActionResult> Create()
    {
        await ChargerProduitsAsync();
        return View(new CreerVenteDto
        {
            DateVente = DateOnly.FromDateTime(DateTime.Today),
            Lignes = { new CreerLigneVenteDto { Quantite = 1 } }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreerVenteDto dto)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _service.CreerAsync(dto);
                return RedirectToAction(nameof(Index));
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
        var vente = await _service.ObtenirParIdAsync(id);
        if (vente is null) return NotFound();

        return View(new ModifierVenteDto { Id = vente.Id, DateVente = vente.DateVente });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierVenteDto dto)
    {
        if (!ModelState.IsValid) return View(dto);

        return await _service.ModifierAsync(dto)
            ? RedirectToAction(nameof(Details), new { id = dto.Id })
            : NotFound();
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vente = await _service.ObtenirParIdAsync(id);
        return vente is null ? NotFound() : View(vente);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        return await _service.SupprimerAsync(id)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }
}