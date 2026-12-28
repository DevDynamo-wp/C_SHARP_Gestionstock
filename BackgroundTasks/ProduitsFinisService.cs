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
    IOptions<EmailSettings> options,
    IOptionsMonitor<PlanificationSettings> planifications,
    ILogger<ProduitsFinisService> logger)
    : base(scopeFactory, options, planifications.Get("ProduitsFinis"), logger) { }


    protected override string PrefixeSujet => "Produits finis";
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

        await emailService.EnvoyerAsync(Planification.DestinatairesOu(Settings.Responsable),
            $"Produits finis du {maintenant:dd/MM/yyyy}", message, token);
    }
}