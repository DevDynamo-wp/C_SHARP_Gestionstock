using GestionProduits.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Controllers;

public class JournalEmailsController : Controller
{
    private readonly AppDbContext _context;

    public JournalEmailsController(AppDbContext context) => _context = context;

    // Les 100 derniers envois
    public async Task<IActionResult> Index() =>
        View(await _context.JournalEmails
            .AsNoTracking()
            .OrderByDescending(j => j.DateEnvoi)
            .Take(100)
            .ToListAsync());
}