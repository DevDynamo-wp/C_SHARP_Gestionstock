using GestionProduits.Data;
using GestionProduits.Helpers;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public class PointVentesService : TacheProgrammee
{
    public PointVentesService(IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options, ILogger<PointVentesService> logger)
        : base(scopeFactory, options, logger) { }

    protected override DayOfWeek[] Jours => new[] { DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

    protected override async Task ExecuterTacheAsync(AppDbContext context,
        IEmailService emailService, DateTime maintenant, CancellationToken token)
    {
        var fin = DateOnly.FromDateTime(maintenant);
        var debut = fin.AddDays(maintenant.DayOfWeek == DayOfWeek.Wednesday ? -4 : -1);

        var ventes = await context.Ventes
            .AsNoTracking()
            .Include(v => v.LignesVente)
            .ThenInclude(l => l.produit)
            .Where(v => v.DateVente >= debut && v.DateVente <= fin)
            .ToListAsync(token);

        // Regroupe toutes les lignes par produit
        var parProduit = ventes
            .SelectMany(v => v.LignesVente)
            .GroupBy(l => l.produit!.Nom)
            .Select(g => new[]
            {
                g.Key,
                g.Sum(l => l.Quantite).ToString(),
                g.Sum(l => l.PrixUnitaire * l.Quantite).ToString("N2")
            });

        var message = $"<p>Ventes du {debut:dd/MM/yyyy} au {fin:dd/MM/yyyy} : "
            + $"{ventes.Count} vente(s), total {ventes.Sum(v => v.TotalVente):N2}</p>"
            + TableauHtml.Construire(new[] { "Produit", "Quantité", "Montant" }, parProduit);

        await emailService.EnvoyerAsync(Settings.Responsable, "Point des ventes", message, token);
    }
}