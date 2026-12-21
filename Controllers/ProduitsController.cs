using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GestionProduits.Controllers;

public class ProduitsController : Controller
{
    private readonly IProduitService _service;

    public ProduitsController(IProduitService service)
    {
        _service = service;
    }

    // GET: /Produits
    public async Task<IActionResult> Index()
    {
        var produits = await _service.ObtenirToutesAsync();
        return View(produits);
    }

    // GET: /Produits/Create
    public IActionResult Create()
    {
        return View(new CreerProduitDto());
    }

    // POST: /Produits/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreerProduitDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        await _service.CreerAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    // GET: /Produits/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var categorie = await _service.ObtenirParIdAsync(id);

        if (categorie is null)
        {
            return NotFound();
        }

        var dto = new ModifierProduitDto
        {
            Id = categorie.Id,
            Nom = categorie.Nom,
            Description = categorie.Description
        };

        return View(dto);
    }

    // POST: /Produits/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierProduitDto dto)
    {
        if (!ModelState.IsValid)
        {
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
        var categorie = await _service.ObtenirParIdAsync(id);

        if (categorie is null)
        {
            return NotFound();
        }

        return View(categorie);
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