using GestionProduits.Data;
using GestionProduits.Helpers;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public class PointVentesService : TacheProgrammee
{
    public PointVentesService(
        IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options,
        IOptionsMonitor<PlanificationSettings> planifications,
        ILogger<PointVentesService> logger
    )
        : base(scopeFactory, options, planifications.Get("PointVentes"), logger) { }

    protected override string PrefixeSujet => "Point des ventes";

    protected override async Task ExecuterTacheAsync(
        AppDbContext context,
        IEmailService emailService,
        DateTime maintenant,
        CancellationToken token
    )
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

        // Mêmes jours, une semaine plus tôt
        var debutAvant = debut.AddDays(-7);
        var finAvant = fin.AddDays(-7);

        // La base calcule directement la somme (0 s'il n'y a aucune vente)
        var totalAvant = await context
            .Ventes.Where(v => v.DateVente >= debutAvant && v.DateVente <= finAvant)
            .SumAsync(v => v.TotalVente, token);

        var total = ventes.Sum(v => v.TotalVente);

        // Pas de pourcentage possible si la période précédente est à 0
        var evolution =
            totalAvant == 0
                ? "pas de vente à comparer"
                : $"{(total - totalAvant) / totalAvant * 100:+0.0;-0.0;0.0} %";

        var comparaison = $"<p>Semaine précédente : {totalAvant:N2}. Évolution : {evolution}.</p>";
        string message;
        var fichiers = new List<PieceJointe>();

        if (!ventes.Any(v => v.LignesVente.Any()))
        {
            message =
                $"<p>Bonjour,</p><p>Aucune vente n'a été enregistrée {periode}.</p>" + comparaison;
        }
        else
        {
            var parProduit = ventes
                .SelectMany(v => v.LignesVente)
                .GroupBy(l => l.produit!.Nom)
                .OrderByDescending(g => g.Sum(l => l.Quantite)) // les plus vendus d'abord
                .Select(
                    (g, index) =>
                        new[]
                        {
                            index < 5 ? $"★ {index + 1}" : $"{index + 1}",
                            g.Key,
                            g.Sum(l => l.Quantite).ToString(),
                            g.Sum(l => l.PrixUnitaire * l.Quantite).ToString("N2"),
                        }
                );

            message =
                $"<p>Ventes {periode} : {ventes.Count} vente(s), total {total:N2}</p>"
                + comparaison
                + TableauHtml.Construire(
                    new[] { "Rang", "Produit", "Quantité", "Montant" },
                    parProduit
                );
            var nom = $"ventes_{debut:yyyyMMdd}_{fin:yyyyMMdd}";
            fichiers.Add(new PieceJointe($"{nom}.xlsx", ExcelVentes.Construire(ventes)));
            fichiers.Add(new PieceJointe($"{nom}.pdf", PdfVentes.Construire(ventes, debut, fin)));
        }

        await emailService.EnvoyerAsync(Planification.DestinatairesOu(Settings.Responsable),
            "Point des ventes", message, token, fichiers);
        }
}
