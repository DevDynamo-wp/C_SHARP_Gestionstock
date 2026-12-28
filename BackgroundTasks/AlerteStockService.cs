using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using GestionProduits.Helpers;

namespace GestionProduits.BackgroundTasks;

/// <summary>
/// Tâche de fond : toutes les heures, cherche les produits dont le stock est à 0
/// et prévient le responsable par email.
/// Hériter de BackgroundService permet à ASP.NET de la démarrer avec
/// l'application et de l'arrêter avec elle.
/// </summary>
public class AlerteStockService : BackgroundService
{
    // Délai entre deux vérifications
    private readonly PlanificationSettings _planification;

    // La tâche vit aussi longtemps que l'application (singleton), alors que
    // AppDbContext est "scoped". On crée donc un scope à chaque vérification.
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EmailSettings _settings;
    private readonly ILogger<AlerteStockService> _logger;

    public AlerteStockService(IServiceScopeFactory scopeFactory,
                              IOptions<EmailSettings> options,
                              IOptionsMonitor<PlanificationSettings> planifications,
                              ILogger<AlerteStockService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _planification = planifications.Get("AlerteStock");
        _logger = logger;
    }

    // Méthode appelée une fois, au démarrage de l'application.
    // stoppingToken est déclenché quand l'application s'arrête.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(_planification.IntervalleMinutes));

        // do/while : une première vérification immédiate, puis une par heure
        do
        {
            try
            {
                // On ne vérifie que les jours configurés
                if (_planification.Jours.Contains(TacheProgrammee.Maintenant().DayOfWeek))
                    await VerifierStockAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Une erreur (Gmail ou base indisponible) ne doit pas arrêter
                // l'application : on la journalise et on réessaie dans 1 heure.
                _logger.LogError(ex, "Échec de la vérification du stock.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task VerifierStockAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        // 1. Réarmer l'alerte des produits réapprovisionnés
        var reapprovisionnes = await context.Produits
            .Where(p => p.AlerteEnvoyee && p.QuantiteStock > p.SeuilAlerte)
            .ToListAsync(stoppingToken);
        reapprovisionnes.ForEach(p => p.AlerteEnvoyee = false);
        await context.SaveChangesAsync(stoppingToken);

        // 2. Produits sous leur seuil (suivis par EF, car on va les modifier)
        var concernes = await context.Produits
            .Where(p => p.QuantiteStock <= p.SeuilAlerte)
            .OrderBy(p => p.Nom)
            .ToListAsync(stoppingToken);

        // 3. Aucun nouveau produit : pas d'email
        if (concernes.All(p => p.AlerteEnvoyee)) return;

        var message = "<p>Produits à réapprovisionner :</p>" + TableauHtml.Construire(
            new[] { "Produit", "Quantité", "Seuil" },
            concernes.Select(p => new[]
            {
                p.Nom, p.QuantiteStock.ToString(), p.SeuilAlerte.ToString()
            }));

        await emailService.EnvoyerAsync(_planification.DestinatairesOu(_settings.Responsable),
            $"Stock faible : {concernes.Count} produit(s)", message, stoppingToken);

        // 4. Marquer seulement après un envoi réussi
        concernes.ForEach(p => p.AlerteEnvoyee = true);
        await context.SaveChangesAsync(stoppingToken);
    }
}