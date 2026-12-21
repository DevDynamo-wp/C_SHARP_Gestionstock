using GestionProduits.DTOs;
using GestionProduits.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GestionProduits.Controllers;

public class CategoriesController : Controller
{
    private readonly ICategorieService _service;

    public CategoriesController(ICategorieService service)
    {
        _service = service;
    }

    // GET: /Categories
    public async Task<IActionResult> Index()
    {
        var categories = await _service.ObtenirToutesAsync();
        return View(categories);
    }

    // GET: /Categories/Create
    public IActionResult Create()
    {
        return View(new CreerCategorieDto());
    }

    // POST: /Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreerCategorieDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        await _service.CreerAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    // GET: /Categories/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var categorie = await _service.ObtenirParIdAsync(id);

        if (categorie is null)
        {
            return NotFound();
        }

        var dto = new ModifierCategorieDto
        {
            Id = categorie.Id,
            Nom = categorie.Nom,
            Description = categorie.Description
        };

        return View(dto);
    }

    // POST: /Categories/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierCategorieDto dto)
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

    // GET: /Categories/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var categorie = await _service.ObtenirParIdAsync(id);

        if (categorie is null)
        {
            return NotFound();
        }

        return View(categorie);
    }

    // POST: /Categories/Delete/5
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