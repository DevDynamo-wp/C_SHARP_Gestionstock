using ClosedXML.Excel;
using GestionProduits.Models;

namespace GestionProduits.Helpers;

public static class ExcelVentes
{
    public static byte[] Construire(IEnumerable<Vente> ventes)
    {
        using var classeur = new XLWorkbook();
        var feuille = classeur.Worksheets.Add("Ventes");

        // En-têtes sur la ligne 1
        string[] entetes = { "Date", "Référence", "Produit", "Quantité", "Prix unitaire", "Sous-total" };
        for (var i = 0; i < entetes.Length; i++)
            feuille.Cell(1, i + 1).Value = entetes[i];
        feuille.Row(1).Style.Font.Bold = true;

        var ligne = 2;
        foreach (var vente in ventes.OrderBy(v => v.DateVente))
        {
            foreach (var article in vente.LignesVente)
            {
                feuille.Cell(ligne, 1).Value = vente.DateVente.ToDateTime(TimeOnly.MinValue);
                feuille.Cell(ligne, 2).Value = vente.Reference;
                feuille.Cell(ligne, 3).Value = article.produit!.Nom;
                feuille.Cell(ligne, 4).Value = article.Quantite;
                feuille.Cell(ligne, 5).Value = article.PrixUnitaire;
                feuille.Cell(ligne, 6).Value = article.PrixUnitaire * article.Quantite;
                ligne++;
            }
        }

        feuille.Column(1).Style.DateFormat.Format = "dd/MM/yyyy";
        feuille.Columns().AdjustToContents();

        // Le fichier est créé en mémoire, rien n'est écrit sur le disque
        using var flux = new MemoryStream();
        classeur.SaveAs(flux);
        return flux.ToArray();
    }
}