namespace GestionProduits.Models;

// Une ligne par tentative d'envoi
public class JournalEmail
{
    public int Id { get; set; }
    public string Destinataire { get; set; } = string.Empty;
    public string Sujet { get; set; } = string.Empty;
    public DateTime DateEnvoi { get; set; }  // en UTC
    public bool Reussi { get; set; }
    public string? Erreur { get; set; }
}