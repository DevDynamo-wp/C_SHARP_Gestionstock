using GestionProduits.BackgroundTasks;
using GestionProduits.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Controllers;

// Ce que la page affiche pour chaque tâche
public record TacheSuivi(string Nom, DateTime? DernierEnvoi, DateTime ProchainEnvoi);

public class JournalEmailsController : Controller
{
    private readonly AppDbContext _context;
    private readonly TacheProgrammee[] _taches;

    public JournalEmailsController(AppDbContext context,
        PointVentesService pointVentes, ProduitsFinisService produitsFinis)
    {
        _context = context;
        _taches = new TacheProgrammee[] { pointVentes, produitsFinis };
    }

    public async Task<IActionResult> Index()
    {
        var suivi = new List<TacheSuivi>();
        foreach (var tache in _taches)
        {
            // Date du dernier envoi réussi (null s'il n'y en a aucun)
            var dernier = await _context.JournalEmails
                .Where(j => j.Reussi && j.Sujet.StartsWith(tache.Nom))
                .MaxAsync(j => (DateTime?)j.DateEnvoi);

            suivi.Add(new TacheSuivi(tache.Nom, dernier, tache.ProchainEnvoi));
        }
        ViewBag.Taches = suivi;

        return View(await _context.JournalEmails
            .AsNoTracking()
            .OrderByDescending(j => j.DateEnvoi)
            .Take(100)
            .ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Envoyer(string nom)
    {
        var tache = _taches.FirstOrDefault(t => t.Nom == nom);
        if (tache is null) return NotFound();

        try
        {
            await tache.EnvoyerMaintenantAsync();
            TempData["Message"] = $"{nom} : email envoyé.";
        }
        catch (Exception ex)
        {
            TempData["Message"] = $"{nom} : échec ({ex.Message})";
        }

        return RedirectToAction(nameof(Index));
    }
}