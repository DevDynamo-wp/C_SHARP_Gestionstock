using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

/// <summary>
/// Base des tâches exécutées certains jours à une heure fixe.
/// "abstract" : on ne l'utilise pas directement, on en hérite.
/// </summary>
public abstract class TacheProgrammee : BackgroundService
{
    // Heure du Bénin, même si le serveur est réglé sur un autre fuseau
    private static readonly TimeZoneInfo Fuseau =
        TimeZoneInfo.FindSystemTimeZoneById("Africa/Porto-Novo");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger _logger;
    protected readonly EmailSettings Settings;

    protected TacheProgrammee(IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options, ILogger logger)
    {
        _scopeFactory = scopeFactory;
        Settings = options.Value;
        _logger = logger;
    }

    // Chaque tâche précise ses jours, son heure et son travail
    protected abstract DayOfWeek[] Jours { get; }
    protected virtual TimeOnly Heure => new(15, 50);
    protected abstract Task ExecuterTacheAsync(AppDbContext context,
        IEmailService emailService, DateTime maintenant, CancellationToken token);

    private static DateTime Maintenant() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Fuseau);

    // Premier jour prévu, à l'heure voulue, strictement après "apres"
    private DateTime ProchaineExecution(DateTime apres)
    {
        var date = apres.Date + Heure.ToTimeSpan();
        while (date <= apres || !Jours.Contains(date.DayOfWeek))
            date = date.AddDays(1);
        return date;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reference = Maintenant();

        while (!stoppingToken.IsCancellationRequested)
        {
            var prochaine = ProchaineExecution(reference);
            _logger.LogInformation("Prochain envoi : {Date}", prochaine);

            var attente = prochaine - Maintenant();
            if (attente > TimeSpan.Zero)
                await Task.Delay(attente, stoppingToken); // dort jusqu'à l'heure prévue

            try
            {
                using var scope = _scopeFactory.CreateScope();
                await ExecuterTacheAsync(
                    scope.ServiceProvider.GetRequiredService<AppDbContext>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    prochaine, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Échec de la tâche programmée.");
            }

            // Évite d'envoyer deux fois si le réveil a lieu un peu en avance
            var maintenant = Maintenant();
            reference = maintenant > prochaine ? maintenant : prochaine;
        }
    }
}