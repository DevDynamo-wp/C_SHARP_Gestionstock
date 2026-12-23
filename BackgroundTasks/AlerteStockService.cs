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
    private static readonly TimeSpan Intervalle = TimeSpan.FromMinutes(1);

    // La tâche vit aussi longtemps que l'application (singleton), alors que
    // AppDbContext est "scoped". On crée donc un scope à chaque vérification.
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EmailSettings _settings;
    private readonly ILogger<AlerteStockService> _logger;

    public AlerteStockService(IServiceScopeFactory scopeFactory,
                              IOptions<EmailSettings> options,
                              ILogger<AlerteStockService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    // Méthode appelée une fois, au démarrage de l'application.
    // stoppingToken est déclenché quand l'application s'arrête.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalle);

        // do/while : une première vérification immédiate, puis une par heure
        do
        {
            try
            {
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
        // Le scope et ses services sont libérés à la fin de la méthode
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        // 1. Lire les produits en rupture (lecture seule)
        var ruptures = await context.Produits
            .AsNoTracking()
            .Where(p => p.QuantiteStock == 0)
            .OrderBy(p => p.Nom)
            .ToListAsync(stoppingToken);


        // 4. Construire les lignes du tableau : une ligne <tr> par produit.
        // HtmlEncode empêche un nom contenant < ou & de casser le HTML.
        // Les styles sont écrits sur chaque cellule, car Gmail les respecte mieux ainsi.
        if (ruptures.Count == 0) return; // rien à signaler

        var message = "<p>Produits en rupture de stock :</p>" + TableauHtml.Construire(
            new[] { "Produit", "Quantité" },
            ruptures.Select(p => new[] { p.Nom, p.QuantiteStock.ToString() }));

        await emailService.EnvoyerAsync(_settings.Responsable,
            $"Rupture de stock : {ruptures.Count} produit(s)", message, stoppingToken);

        _logger.LogInformation("Alerte envoyée pour {Nombre} produit(s).", ruptures.Count);
    }
}