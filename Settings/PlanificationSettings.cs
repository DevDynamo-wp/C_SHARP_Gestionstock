namespace GestionProduits.Settings;

// Réglages de planification d'une tâche
public class PlanificationSettings
{
    public DayOfWeek[] Jours { get; set; } = Array.Empty<DayOfWeek>();
    public TimeOnly? Heure { get; set; }      // tâches à heure fixe
    public int IntervalleMinutes { get; set; } // alerte de stock
}