using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Services;
using Microsoft.EntityFrameworkCore;
using GestionProduits.BackgroundTasks;
using GestionProduits.Settings;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est introuvable.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<ICategorieService, CategorieService>();
builder.Services.AddScoped<IProduitService, ProduitService>();
builder.Services.AddScoped<IVenteService, VenteService>();
builder.Services.AddScoped<ILigneVenteService, LigneVenteService>();

builder.Services.AddControllersWithViews();

// Lie la section "Email" de la configuration à la classe EmailSettings
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));

// Service d'envoi d'email
builder.Services.AddScoped<IEmailService, EmailService>();

// Une configuration nommée par tâche, vérifiée dès le démarrage
foreach (var nom in new[] { "AlerteStock", "PointVentes", "ProduitsFinis" })
{
    builder.Services.AddOptions<PlanificationSettings>(nom)
        .Bind(builder.Configuration.GetSection($"Planification:{nom}"))
        .Validate(p => p.Jours.Length > 0
                && (nom == "AlerteStock" ? p.IntervalleMinutes > 0 : p.Heure != null),
            $"Planification:{nom} est incomplète dans appsettings.json.")
        .ValidateOnStart();
}

// Tâche de fond, démarrée automatiquement avec l'application
builder.Services.AddHostedService<AlerteStockService>();

// Une seule instance, utilisée par la planification ET par le contrôleur
builder.Services.AddSingleton<PointVentesService>();
builder.Services.AddSingleton<ProduitsFinisService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<PointVentesService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<ProduitsFinisService>());
// Licence obligatoire, sinon la génération du PDF échoue
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
