namespace GestionProduits.Interfaces;

/// <summary>
/// Contrat d'envoi d'email. Le reste de l'application ne sait pas
/// que Gmail est utilisé : on pourra changer de fournisseur sans le modifier.
/// </summary>
public interface IEmailService
{
    Task EnvoyerAsync(string destinataire, string sujet, string message,
                      CancellationToken cancellationToken = default);
}