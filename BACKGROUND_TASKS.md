# Tâches de fond et envoi d'emails (GestionProduits)

## 1. Vue d'ensemble

Une tâche de fond travaille toute seule, sans qu'un utilisateur clique.
Elle démarre et s'arrête avec l'application.

| Tâche | Quand | Contenu | Si rien à signaler |
|---|---|---|---|
| AlerteStockService | au démarrage, puis toutes les heures | produits à 0 | aucun email |
| PointVentesService | mercredi et vendredi à 17h | ventes par produit | email avec total à 0 |
| ProduitsFinisService | lundi à samedi à 17h | produits à 0 | email « Aucun produit fini » |

Heure de référence des envois à 17h : le Bénin.

### Le mécanisme

    Program.cs (AddHostedService)
        -> la tâche attend le bon moment
        -> elle ouvre un scope
        -> elle lit la base (AppDbContext)
        -> elle construit un tableau HTML
        -> EmailService envoie via Gmail

### Vocabulaire

- **BackgroundService** : classe .NET dont on hérite pour créer une tâche de fond.
- **Scope** : boîte temporaire contenant des objets (ex. la connexion à la base),
  nettoyée à la fin. Une requête web en crée une automatiquement ; une tâche
  de fond doit la créer elle-même.
- **Injection de dépendances** : .NET fournit les objets au constructeur.
- **CancellationToken** : signal d'arrêt de l'application.

## 2. Prérequis

- Une application ASP.NET Core avec Entity Framework Core.
- Les modèles : `Produit` (Nom, QuantiteStock), `Vente` (DateVente, TotalVente,
  LignesVente) et `LigneVente` (produit, Quantite, PrixUnitaire).
- `AppDbContext` avec `Produits` et `Ventes`.
- La bibliothèque d'email : `dotnet add package MailKit`
- Un compte Gmail avec la validation en deux étapes et un mot de passe
  d'application (https://myaccount.google.com/apppasswords).

### Fichiers

    Settings/EmailSettings.cs
    Interfaces/IEmailService.cs
    Services/EmailService.cs
    Helpers/TableauHtml.cs
    BackgroundTasks/AlerteStockService.cs
    BackgroundTasks/TacheProgrammee.cs
    BackgroundTasks/PointVentesService.cs
    BackgroundTasks/ProduitsFinisService.cs
    Program.cs

## 3. La configuration et les variables d'environnement

### Le principe

Le code ne contient aucune adresse ni aucun mot de passe. Il lit une
**configuration**, que .NET assemble à partir de plusieurs sources.
En cas de doublon, la source la plus basse dans ce tableau gagne :

| Ordre | Source | Usage | Envoyée sur Git ? |
|---|---|---|---|
| 1 | appsettings.json | valeurs non sensibles | oui |
| 2 | appsettings.Development.json | réglages de développement | oui par défaut |
| 3 | user secrets (Development seulement) | secrets sur ton PC | non |
| 4 | variables d'environnement | secrets sur le serveur | non |
| 5 | arguments de la ligne de commande | essais ponctuels | non |

**Règle : aucun mot de passe dans un fichier envoyé sur Git.**

### Les noms des clés

La même clé s'écrit différemment selon la source :

| Source | Écriture |
|---|---|
| JSON | `"Email": { "MotDePasse": "..." }` |
| user secrets | `Email:MotDePasse` |
| variable d'environnement | `Email__MotDePasse` (deux tirets bas) |

### Étape A : les valeurs non sensibles, dans appsettings.json

```json
"Email": {
  "Serveur": "smtp.gmail.com",
  "Port": 587,
  "Expediteur": "",
  "MotDePasse": "",
  "Responsable": ""
}
```

### Étape B : les valeurs réelles, au choix

User secrets (conseillé en développement), stockés hors du projet,
non chiffrés :

```powershell
dotnet user-secrets init
dotnet user-secrets set "Email:Expediteur" "expediteur@gmail.com"
dotnet user-secrets set "Email:MotDePasse" "motdepasseapplication"
dotnet user-secrets set "Email:Responsable" "responsable@exemple.com"
dotnet user-secrets list
```

Variables d'environnement, pour le terminal ouvert uniquement :

```powershell
$env:Email__Expediteur  = "expediteur@gmail.com"
$env:Email__MotDePasse  = "motdepasseapplication"
$env:Email__Responsable = "responsable@exemple.com"
dotnet run
```

Variable d'environnement permanente (rouvrir ensuite le terminal) :

```powershell
[Environment]::SetEnvironmentVariable("Email__MotDePasse", "motdepasseapplication", "User")
```

Contrairement à Django avec django-environ, .NET ne lit pas de fichier `.env`
par défaut.

### Étape C : comment la valeur arrive dans le code

1. La classe `EmailSettings` décrit la section `Email`.
2. `Program.cs` relie les deux :
   `Configure<EmailSettings>(builder.Configuration.GetSection("Email"))`
3. Un service demande `IOptions<EmailSettings>` dans son constructeur.
4. Il lit `options.Value.MotDePasse`.

Les noms des propriétés doivent correspondre aux clés. Après un changement
de valeur, redémarre l'application.

## 4. Le code

### Settings/EmailSettings.cs

```csharp
namespace GestionProduits.Settings;

// Une propriété par clé de la section "Email"
public class EmailSettings
{
    public string Serveur { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;          // port STARTTLS
    public string Expediteur { get; set; } = string.Empty;
    public string MotDePasse { get; set; } = string.Empty; // mot de passe d'application
    public string Responsable { get; set; } = string.Empty;
}
```

### Interfaces/IEmailService.cs

```csharp
namespace GestionProduits.Interfaces;

// Les tâches ignorent quel fournisseur envoie l'email
public interface IEmailService
{
    Task EnvoyerAsync(string destinataire, string sujet, string message,
                      CancellationToken cancellationToken = default);
}
```

### Services/EmailService.cs

```csharp
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace GestionProduits.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;

    public EmailService(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string message,
                                   CancellationToken cancellationToken = default)
    {
        // 1. Construire le message (en HTML pour afficher des tableaux)
        var email = new MimeMessage();
        email.From.Add(MailboxAddress.Parse(_settings.Expediteur));
        email.To.Add(MailboxAddress.Parse(destinataire));
        email.Subject = sujet;
        email.Body = new TextPart("html") { Text = message };

        // 2. Connexion chiffrée, identification, envoi, déconnexion
        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.Serveur, _settings.Port,
                                  SecureSocketOptions.StartTls, cancellationToken);
        await client.AuthenticateAsync(_settings.Expediteur, _settings.MotDePasse,
                                       cancellationToken);
        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
```

### Helpers/TableauHtml.cs

```csharp
using System.Net;

namespace GestionProduits.Helpers;

public static class TableauHtml
{
    private const string Style = "border:1px solid #ccc; padding:8px;";

    public static string Construire(string[] entetes, IEnumerable<string[]> lignes)
    {
        // HtmlEncode empêche un texte contenant < ou & de casser le HTML
        var tete = string.Concat(entetes.Select(e =>
            $"<th style=\"{Style}\">{WebUtility.HtmlEncode(e)}</th>"));

        var corps = string.Concat(lignes.Select(ligne => "<tr>" + string.Concat(ligne.Select(v =>
            $"<td style=\"{Style}\">{WebUtility.HtmlEncode(v)}</td>")) + "</tr>"));

        return $"<table style=\"border-collapse:collapse;\"><tr>{tete}</tr>{corps}</table>";
    }
}
```

### BackgroundTasks/AlerteStockService.cs (tâche à intervalle)

```csharp
using GestionProduits.Data;
using GestionProduits.Helpers;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public class AlerteStockService : BackgroundService
{
    private static readonly TimeSpan Intervalle = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EmailSettings _settings;
    private readonly ILogger<AlerteStockService> _logger;

    public AlerteStockService(IServiceScopeFactory scopeFactory,
        IOptions<EmailSettings> options, ILogger<AlerteStockService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    // Appelée une fois au démarrage
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalle);

        do // première vérification immédiate
        {
            try
            {
                await VerifierStockAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // L'application continue ; nouvel essai au prochain passage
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

        var ruptures = await context.Produits
            .AsNoTracking() // lecture seule
            .Where(p => p.QuantiteStock == 0)
            .OrderBy(p => p.Nom)
            .ToListAsync(stoppingToken);

        if (ruptures.Count == 0) return;

        var message = "<p>Produits en rupture de stock :</p>" + TableauHtml.Construire(
            new[] { "Produit", "Quantité" },
            ruptures.Select(p => new[] { p.Nom, p.QuantiteStock.ToString() }));

        await emailService.EnvoyerAsync(_settings.Responsable,
            $"Rupture de stock : {ruptures.Count} produit(s)", message, stoppingToken);

        _logger.LogInformation("Alerte envoyée pour {Nombre} produit(s).", ruptures.Count);
    }
}
```

### BackgroundTasks/TacheProgrammee.cs (base des tâches à heure fixe)

Elle calcule la prochaine date prévue, dort jusque-là, exécute, puis recommence.

```csharp
using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Settings;
using Microsoft.Extensions.Options;

namespace GestionProduits.BackgroundTasks;

public abstract class TacheProgrammee : BackgroundService
{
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

    // À définir dans chaque tâche
    protected abstract DayOfWeek[] Jours { get; }
    protected virtual TimeOnly Heure => new(17, 0);
    protected abstract Task ExecuterTacheAsync(AppDbContext context,
        IEmailService emailService, DateTime maintenant, CancellationToken token);

    private static DateTime Maintenant() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Fuseau);

    // Premier jour autorisé, à l'heure voulue, après "apres"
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
                await Task.Delay(attente, stoppingToken);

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

            // Évite un double envoi si le réveil est un peu en avance
            var maintenant = Maintenant();
            reference = maintenant > prochaine ? maintenant : prochaine;
        }
    }
}
```

### BackgroundTasks/PointVentesService.cs

Le mercredi couvre samedi à mercredi ; le vendredi couvre jeudi et vendredi.

```csharp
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

    protected override DayOfWeek[] Jours => new[] { DayOfWeek.Wednesday, DayOfWeek.Friday };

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

        // Une ligne de tableau par produit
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
```

### BackgroundTasks/ProduitsFinisService.cs

```csharp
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
```

### Program.cs (avant `builder.Build()`)

```csharp
using GestionProduits.BackgroundTasks;
using GestionProduits.Settings;

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddHostedService<AlerteStockService>();
builder.Services.AddHostedService<PointVentesService>();
builder.Services.AddHostedService<ProduitsFinisService>();
```

Les lignes `using` se placent en haut du fichier.

## 5. Ajouter une nouvelle tâche

1. Créer une classe qui hérite de `TacheProgrammee`.
2. Définir `Jours`, et `Heure` si ce n'est pas 17h :
   `protected override TimeOnly Heure => new(8, 30);`
3. Écrire `ExecuterTacheAsync`.
4. L'enregistrer avec `AddHostedService`.

## 6. Tester

- Alerte : mettre un produit à 0 et lancer l'application.
- Tâches à heure fixe : redéfinir temporairement `Heure` quelques minutes
  plus tard, un jour autorisé, et vérifier le log « Prochain envoi ».
- Remettre la bonne heure après l'essai.

## 7. Dépannage

| Symptôme | Cause probable |
|---|---|
| `ParseException` | adresse vide ou mal formée |
| `AuthenticationException` | mot de passe d'application faux ou supprimé |
| emails répétés | intervalle trop court, ou plusieurs démarrages |
| rien à 17h | application arrêtée à ce moment-là |
| valeur modifiée ignorée | source prioritaire (secret ou variable), ou pas de redémarrage |

## 8. Limites

- L'application doit tourner à l'heure prévue ; un envoi manqué n'est pas rattrapé.
- Un envoi à heure fixe qui échoue n'est retenté qu'à la date suivante.
- Deux instances de l'application envoient chaque email en double.
- Une vente saisie le vendredi après 17h n'apparaît dans aucun point.