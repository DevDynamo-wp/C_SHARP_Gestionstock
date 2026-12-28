using GestionProduits.Data;
using GestionProduits.Interfaces;
using GestionProduits.Models;
using GestionProduits.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace GestionProduits.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly AppDbContext _context;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> options, AppDbContext context,
                        ILogger<EmailService> logger)
    {
        _settings = options.Value;
        _context = context;
        _logger = logger;
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string message,
                                CancellationToken cancellationToken = default,
                                IReadOnlyList<PieceJointe>? piecesJointes = null)
    {
        var journal = new JournalEmail { Destinataire = destinataire, Sujet = sujet };

        try
        {
            for (var essai = 1; ; essai++)
            {
                try
                {
                    await TransmettreAsync(destinataire, sujet, message, piecesJointes, cancellationToken);
                    journal.Reussi = true;
                    break; // envoyé : on sort de la boucle
                }
                // Au dernier essai, le filtre est faux et l'erreur remonte
                catch (Exception ex) when (essai < _settings.Tentatives
                                        && !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, "Essai {Essai} échoué, nouvelle tentative.", essai);
                    await Task.Delay(TimeSpan.FromSeconds(_settings.DelaiSecondes),
                                    cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            journal.Erreur = ex.Message;
            throw;
        }
        finally
        {
            await EnregistrerAsync(journal);
        }
    }

    private async Task TransmettreAsync(string destinataire, string sujet, string message,
                                        IReadOnlyList<PieceJointe>? piecesJointes, CancellationToken token)
    {
        var email = new MimeMessage();
        email.From.Add(MailboxAddress.Parse(_settings.Expediteur));
        // Accepte une ou plusieurs adresses (le point-virgule est converti en virgule)
        email.To.AddRange(InternetAddressList.Parse(destinataire.Replace(';', ',')));
        email.Subject = sujet;
        // BodyBuilder assemble le texte HTML et la pièce jointe
        var corps = new BodyBuilder { HtmlBody = message };
        foreach (var piece in piecesJointes ?? Array.Empty<PieceJointe>())
            corps.Attachments.Add(piece.Nom, piece.Contenu);
        email.Body = corps.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.Serveur, _settings.Port,
                                SecureSocketOptions.StartTls, token);
        await client.AuthenticateAsync(_settings.Expediteur, _settings.MotDePasse, token);
        await client.SendAsync(email, token);

        try { await client.DisconnectAsync(true, token); }
        catch (Exception ex)
        {
            // Le message est déjà parti : ne surtout pas le renvoyer
            _logger.LogWarning(ex, "Erreur à la déconnexion.");
        }
    }

    private async Task EnregistrerAsync(JournalEmail journal)
    {
        try
        {
            journal.DateEnvoi = DateTime.UtcNow;
            _context.JournalEmails.Add(journal);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Un problème de journal ne doit pas faire croire à un échec d'envoi
            _logger.LogError(ex, "Impossible d'enregistrer l'envoi dans le journal.");
        }
    }
}