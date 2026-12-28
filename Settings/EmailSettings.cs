namespace GestionProduits.Settings;

/// <summary>
/// Paramètres d'envoi d'email.
/// Chaque propriété correspond à une clé de la section "Email" de la configuration.
/// </summary>
public class EmailSettings
{
    // Serveur SMTP de Gmail
    public string Serveur { get; set; } = "smtp.gmail.com";

    // 587 = port utilisé avec STARTTLS (connexion chiffrée)
    public int Port { get; set; } = 587;

    // Adresse Gmail qui envoie les messages
    public string Expediteur { get; set; } = string.Empty;

    // Mot de passe d'application Google (PAS le mot de passe du compte)
    public string MotDePasse { get; set; } = string.Empty;

    // Adresse qui reçoit les alertes
    public string Responsable { get; set; } = string.Empty;

    public int Tentatives { get; set; } = 3;
    public int DelaiSecondes { get; set; } = 60;
}