using GestionProduits.Models; 
using Microsoft.EntityFrameworkCore; // donne accès à DbContext, DbSet, etc.

namespace GestionProduits.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Categorie> Categories => Set<Categorie>();

    public DbSet<Produit> Produits => Set<Produit>();
    public DbSet<Vente> Ventes => Set<Vente>();
    public DbSet<LigneVente> LigneVentes => Set<LigneVente>();
    public DbSet<JournalEmail> JournalEmails { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categorie>(entity =>
        {
            entity.Property(c => c.Nom).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<Produit>(entity =>
        {
            entity.Property(p => p.Nom).IsRequired().HasMaxLength(150);
            entity.Property(p => p.Description).HasMaxLength(500);
            entity.Property(p => p.Prix).HasPrecision(18, 2);

            entity.HasOne(p => p.Categorie)
                  .WithMany(c => c.Produits)
                  .HasForeignKey(p => p.CategorieId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vente>(entity =>
        {
            entity.Property(v => v.Reference).IsRequired().HasMaxLength(150);
            entity.Property(v => v.NbreProduit);
            entity.Property(v => v.TotalVente).HasPrecision(18, 2);
        });
        
        modelBuilder.Entity<LigneVente>(entity =>
        {
            entity.Property(l => l.Reference).IsRequired().HasMaxLength(150);
            entity.Property(l => l.PrixUnitaire).HasPrecision(18, 2);

            // Relation avec Vente
            entity.HasOne(l => l.vente)
                .WithMany(v => v.LignesVente)
                .HasForeignKey(l => l.VenteId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relation avec Produit (à adapter selon le nom de ta collection dans Produit)
            entity.HasOne(l => l.produit)
                .WithMany() // ou .WithMany() si Produit n'a pas de liste
                .HasForeignKey(l => l.ProduitId)
                .OnDelete(DeleteBehavior.Restrict);
        });

    }
}