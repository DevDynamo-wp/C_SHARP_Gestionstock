using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using GestionProduits.Models;
using GestionProduits.Data;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    public HomeController(AppDbContext context) => _context = context;

    
    
    public async Task<IActionResult> Index()
    {
        var depuis = DateOnly.FromDateTime(DateTime.Today).AddDays(-6);
        var semaine = _context.Ventes.Where(v => v.DateVente >= depuis);

        ViewBag.Total = await semaine.SumAsync(v => v.TotalVente);
        ViewBag.Nombre = await semaine.CountAsync();

        var aCommander = await _context.Produits.AsNoTracking()
            .Where(p => p.QuantiteStock <= p.SeuilAlerte)
            .OrderBy(p => p.QuantiteStock)
            .ToListAsync();

        return View(aCommander);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
