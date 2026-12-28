using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public abstract class TacheProgrammee : BackgroundService
{
    private static readonly TimeZoneInfo Fuseau = TimeZoneInfo.FindSystemTimeZoneById(
        "Africa/Porto-Novo"
    );

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger _logger;
    protected readonly EmailSettings Settings;
    protected readonly PlanificationSettings Planification;

    // Accès depuis la page de suivi
    public string Nom => PrefixeSujet;
    public DateTime ProchainEnvoi => ProchaineExecution(Maintenant());

    public Task EnvoyerMaintenantAsync() => ExecuterAsync(Maintenant(), CancellationToken.None);

    protected TacheProgrammee(
        IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options,
        PlanificationSettings planification,
        ILogger logger
    )
    {
        _scopeFactory = scopeFactory;
        Settings = options.Value;
        Planification = planification;
        _logger = logger;
    }

    protected abstract Task ExecuterTacheAsync(
        AppDbContext context,
        IEmailService emailService,
        DateTime maintenant,
        CancellationToken token
    );

    // Heure du Bénin, utilisée aussi par l'alerte de stock
    public static DateTime Maintenant() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Fuseau);

    private DateTime ProchaineExecution(DateTime apres)
    {
        var date = apres.Date + Planification.Heure!.Value.ToTimeSpan();
        while (date <= apres || !Planification.Jours.Contains(date.DayOfWeek))
            date = date.AddDays(1);
        return date;
    }

    // Début du sujet de l'email, pour retrouver l'envoi dans le journal
    protected abstract string PrefixeSujet { get; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reference = Maintenant();

        try
        {
            await RattraperAsync(reference, stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Échec du rattrapage.");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var prochaine = ProchaineExecution(reference);
            _logger.LogInformation("{Tache} : prochain envoi le {Date}", GetType().Name, prochaine);

            var attente = prochaine - Maintenant();
            if (attente > TimeSpan.Zero)
                await Task.Delay(attente, stoppingToken);

            try
            {
                await ExecuterAsync(prochaine, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Échec de la tâche programmée.");
            }

            var maintenant = Maintenant();
            reference = maintenant > prochaine ? maintenant : prochaine;
        }
    }

    private async Task ExecuterAsync(DateTime prevue, CancellationToken token)
    {
        using var scope = _scopeFactory.CreateScope();
        await ExecuterTacheAsync(
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            scope.ServiceProvider.GetRequiredService<IEmailService>(),
            prevue,
            token
        );
    }

    private async Task RattraperAsync(DateTime maintenant, CancellationToken token)
    {
        // Dernière date à laquelle l'envoi aurait dû avoir lieu
        var prevue = maintenant.Date + Planification.Heure!.Value.ToTimeSpan();
        while (prevue > maintenant || !Planification.Jours.Contains(prevue.DayOfWeek))
            prevue = prevue.AddDays(-1);

        if (maintenant - prevue > TimeSpan.FromHours(24))
            return; // trop ancien

        var prevueUtc = TimeZoneInfo.ConvertTimeToUtc(prevue, Fuseau);

        using (var scope = _scopeFactory.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var dejaEnvoye = await context.JournalEmails.AnyAsync(
                j => j.Reussi && j.DateEnvoi >= prevueUtc && j.Sujet.StartsWith(PrefixeSujet),
                token
            );
            if (dejaEnvoye)
                return;
        }

        _logger.LogInformation("{Tache} : rattrapage de l'envoi du {Date}", GetType().Name, prevue);
        await ExecuterAsync(prevue, token);
    }
}
