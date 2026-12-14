using System.Security.Cryptography;
using System.Text;

namespace Rotamo.Keycloak.IntegrationTests.Fixtures;

/// <summary>A PKCE verifier and its S256 challenge, as a browser client creates them for one sign-in.</summary>
/// <param name="Verifier">The secret that the client keeps and sends when it exchanges the code.</param>
/// <param name="Challenge">The hash of the verifier, sent in the authorization request.</param>
public sealed record PkcePair(
    string Verifier,
    string Challenge)
{
    /// <summary>Creates a new pair.</summary>
    /// <returns>The pair.</returns>
    public static PkcePair Create()
    {
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        return new PkcePair(verifier, challenge);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
