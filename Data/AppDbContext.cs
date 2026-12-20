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
    }
}