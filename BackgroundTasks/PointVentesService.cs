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
        IOptions<EmailSettings> options,
        IOptionsMonitor<PlanificationSettings> planifications,
        ILogger<PointVentesService> logger)
        : base(scopeFactory, options, planifications.Get("PointVentes"), logger) { }

    protected override string PrefixeSujet => "Produits finis";
    protected override async Task ExecuterTacheAsync(AppDbContext context,
        IEmailService emailService, DateTime maintenant, CancellationToken token)
    {
        var fin = DateOnly.FromDateTime(maintenant);

        // On recule jusqu'au jour d'envoi précédent ; la période commence le lendemain
        var debut = fin;
        while (!Planification.Jours.Contains(debut.AddDays(-1).DayOfWeek))
            debut = debut.AddDays(-1);

        var ventes = await context.Ventes
            .AsNoTracking()
            .Include(v => v.LignesVente)
            .ThenInclude(l => l.produit)
            .Where(v => v.DateVente >= debut && v.DateVente <= fin)
            .ToListAsync(token);

        var periode = $"du {debut:dd/MM/yyyy} au {fin:dd/MM/yyyy}";
        string message;

        if (ventes.Count == 0)
        {
            message = $"<p>Bonjour,</p><p>Aucune vente n'a été enregistrée {periode}.</p>";
        }
        else
        {
            var parProduit = ventes
                .SelectMany(v => v.LignesVente)
                .GroupBy(l => l.produit!.Nom)
                .Select(g => new[]
                {
                    g.Key,
                    g.Sum(l => l.Quantite).ToString(),
                    g.Sum(l => l.PrixUnitaire * l.Quantite).ToString("N2")
                });

            message = $"<p>Ventes {periode} : {ventes.Count} vente(s), "
                + $"total {ventes.Sum(v => v.TotalVente):N2}</p>"
                + TableauHtml.Construire(new[] { "Produit", "Quantité", "Montant" }, parProduit);
        }

        await emailService.EnvoyerAsync(Settings.Responsable, "Point des ventes", message, token);
    }
}