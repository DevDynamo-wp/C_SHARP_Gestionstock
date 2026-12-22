using GestionProduits.Interfaces;
using GestionProduits.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace GestionProduits.Services;

/// <summary>
/// Envoie les emails via le SMTP de Gmail, avec la bibliothèque MailKit.
/// </summary>
public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;

    // IOptions<T> fournit la section de configuration déjà convertie en objet
    public EmailService(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string message,
                                   CancellationToken cancellationToken = default)
    {
        // 1. Construire le message
        var email = new MimeMessage();
        email.From.Add(MailboxAddress.Parse(_settings.Expediteur));
        email.To.Add(MailboxAddress.Parse(destinataire));
        email.Subject = sujet;
        // "html" permet d'afficher un tableau dans l'email
        email.Body = new TextPart("html") { Text = message };

        // 2. "using" ferme proprement la connexion à la fin de la méthode
        using var client = new SmtpClient();

        // 3. Se connecter puis passer en connexion chiffrée (STARTTLS)
        await client.ConnectAsync(_settings.Serveur, _settings.Port,
                                  SecureSocketOptions.StartTls, cancellationToken);

        // 4. S'identifier auprès de Gmail
        await client.AuthenticateAsync(_settings.Expediteur, _settings.MotDePasse,
                                       cancellationToken);

        // 5. Envoyer puis se déconnecter
        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}