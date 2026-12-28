using System.Globalization;
using GestionProduits.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GestionProduits.Helpers;

public static class PdfVentes
{
    // Format français avec un espace ordinaire, pris en charge par la police du PDF
    private static readonly NumberFormatInfo Format = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ","
    };

    public static byte[] Construire(IEnumerable<Vente> ventes, DateOnly debut, DateOnly fin)
    {
        var liste = ventes.OrderBy(v => v.DateVente).ToList();

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(10));

            page.Header().Text($"Ventes du {debut:dd/MM/yyyy} au {fin:dd/MM/yyyy}")
                .FontSize(16).Bold();

            page.Content().PaddingVertical(10).Column(colonne =>
            {
                colonne.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(60);  // Date
                        c.RelativeColumn(3);   // Référence
                        c.RelativeColumn(3);   // Produit
                        c.ConstantColumn(30);  // Quantité
                        c.ConstantColumn(65);  // Prix
                        c.ConstantColumn(70);  // Sous-total
                    });

                    // L'en-tête est répété sur chaque page
                    table.Header(entete =>
                    {
                        foreach (var titre in new[] { "Date", "Référence", "Produit", "Qté", "Prix", "Sous-total" })
                            entete.Cell().BorderBottom(1).Padding(3).Text(titre).Bold();
                    });

                    foreach (var vente in liste)
                    foreach (var article in vente.LignesVente)
                    {
                        string[] valeurs =
                        {
                            vente.DateVente.ToString("dd/MM/yyyy"),
                            vente.Reference,
                            article.produit!.Nom,
                            article.Quantite.ToString(),
                            article.PrixUnitaire.ToString("N2", Format),
                            (article.PrixUnitaire * article.Quantite).ToString("N2", Format)
                        };

                        foreach (var valeur in valeurs)
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                 .Padding(3).Text(valeur);
                    }
                });

                colonne.Item().PaddingTop(10).AlignRight()
                    .Text($"Total : {liste.Sum(v => v.TotalVente).ToString("N2", Format)}").Bold();
            });

            // Numéro de page
            page.Footer().AlignCenter().Text(t =>
            {
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        })).GeneratePdf(); // le PDF est créé en mémoire
    }
}