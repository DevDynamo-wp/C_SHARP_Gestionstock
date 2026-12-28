namespace GestionProduits.Settings;

// Réglages de planification d'une tâche
public class PlanificationSettings
{
    public DayOfWeek[] Jours { get; set; } = Array.Empty<DayOfWeek>();
    public TimeOnly? Heure { get; set; }      // tâches à heure fixe
    public int IntervalleMinutes { get; set; } // alerte de stock
    public string? Destinataires { get; set; } // facultatif, séparés par des virgules

    // Les destinataires de la tâche, sinon le responsable par défaut
    public string DestinatairesOu(string parDefaut) =>
        string.IsNullOrWhiteSpace(Destinataires) ? parDefaut : Destinataires;
}