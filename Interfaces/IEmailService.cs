namespace GestionProduits.Interfaces;

// Un fichier à joindre : son nom et son contenu
public record PieceJointe(string Nom, byte[] Contenu);

public interface IEmailService
{
    // pieceJointe est facultative : les appels existants ne changent pas
    Task EnvoyerAsync(string destinataire, string sujet, string message,
                      CancellationToken cancellationToken = default,
                      IReadOnlyList<PieceJointe>? piecesJointes = null);
}