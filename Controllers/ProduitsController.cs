using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionProduits.Controllers;

public class ProduitsController : Controller
{
    private readonly IProduitService _service;
    private readonly ICategorieService _categorieService;

    public ProduitsController(
        IProduitService service,
        ICategorieService categorieService)
    {
        _service = service;
        _categorieService = categorieService;
    }

    private async Task ChargerCategoriesAsync(int categorieId = 0)
{
    var categories = await _categorieService.ObtenirToutesAsync();
    ViewBag.Categories = new SelectList(categories, "Id", "Nom", categorieId);
}


    // GET: /Produits
    public async Task<IActionResult> Index()
    {
        var produits = await _service.ObtenirToutesAsync();
        await ChargerCategoriesAsync();
        return View(produits);
    }

    // GET: /Produits/Create
    public async Task<IActionResult> Create()
    {
        await ChargerCategoriesAsync();
        return View(new CreerProduitDto());
    }

    // POST: /Produits/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreerProduitDto dto)
    {
        if (!ModelState.IsValid)
        {
            await ChargerCategoriesAsync();
            return View(dto);
        }

        await _service.CreerAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    // GET: /Produits/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var produit = await _service.ObtenirParIdAsync(id);

        if (produit is null)
        {
            return NotFound();
        }

        var dto = new ModifierProduitDto
        {
            Id = produit.Id,
            Nom = produit.Nom,
            CategorieId = produit.CategorieId,
            Prix = produit.Prix,
            QuantiteStock = produit.QuantiteStock,
            Description = produit.Description,
            SeuilAlerte = produit.SeuilAlerte,
            DateCreation = produit.DateCreation
        };

        await ChargerCategoriesAsync(produit.CategorieId);

        return View(dto);
    }

    // POST: /Produits/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierProduitDto dto)
    {
        if (!ModelState.IsValid)
        {
            await ChargerCategoriesAsync();
            return View(dto);
        }

        var modifiee = await _service.ModifierAsync(dto);

        if (!modifiee)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: /Produits/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var produit = await _service.ObtenirParIdAsync(id);

        if (produit is null)
        {
            return NotFound();
        }

        return View(produit);
    }

    // POST: /Produits/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supprimee = await _service.SupprimerAsync(id);

        if (!supprimee)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}