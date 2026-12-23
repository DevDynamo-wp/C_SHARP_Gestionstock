using GestionProduits.Data;
using GestionProduits.Helpers;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public class ProduitsFinisService : TacheProgrammee
{
    public ProduitsFinisService(IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options, ILogger<ProduitsFinisService> logger)
        : base(scopeFactory, options, logger) { }

    // Tous les jours sauf le dimanche
    protected override DayOfWeek[] Jours => new[]
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
        DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
    };

    protected override async Task ExecuterTacheAsync(AppDbContext context,
        IEmailService emailService, DateTime maintenant, CancellationToken token)
    {
        var produits = await context.Produits
            .AsNoTracking()
            .Where(p => p.QuantiteStock == 0)
            .OrderBy(p => p.Nom)
            .ToListAsync(token);

        var message = produits.Count == 0
            ? "<p>Aucun produit fini aujourd'hui.</p>"
            : "<p>Liste des produits finis :</p>" + TableauHtml.Construire(
                new[] { "Produit", "Quantité" },
                produits.Select(p => new[] { p.Nom, p.QuantiteStock.ToString() }));

        await emailService.EnvoyerAsync(Settings.Responsable,
            $"Produits finis du {maintenant:dd/MM/yyyy}", message, token);
    }
}