using System.Net;

namespace GestionProduits.Helpers;

/// <summary>Construit un tableau HTML, réutilisé par tous les emails.</summary>
public static class TableauHtml
{
    private const string Style = "border:1px solid #ccc; padding:8px;";

    public static string Construire(string[] entetes, IEnumerable<string[]> lignes)
    {
        var tete = string.Concat(entetes.Select(e =>
            $"<th style=\"{Style}\">{WebUtility.HtmlEncode(e)}</th>"));

        // Une ligne <tr> par élément, une cellule <td> par valeur
        var corps = string.Concat(lignes.Select(ligne => "<tr>" + string.Concat(ligne.Select(v =>
            $"<td style=\"{Style}\">{WebUtility.HtmlEncode(v)}</td>")) + "</tr>"));

        return $"<table style=\"border-collapse:collapse;\"><tr>{tete}</tr>{corps}</table>";
    }
}