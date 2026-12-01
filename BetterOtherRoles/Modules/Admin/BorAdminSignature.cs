using System.Security.Cryptography;
using System.Text;

namespace BetterOtherRoles.Modules.Admin;

/// <summary>
///     Proof that a player is a BetterOtherRoles admin, checked by the host (admin commands sent by a player who is not
///     the host: <see cref="Roles.BorRoleGuarantees"/>). ECDSA P-256: the private key is made from the admin key of the
///     config (SHA-256 of a prefix and the key) and never leaves the admin's computer; only the public key is in the code
///     (<see cref="PublicKey"/>). The host sends a random challenge, the admin signs it with its request, the host
///     checks the signature: the key never goes through the network, and a changed build cannot sign.
/// </summary>
public static class BorAdminSignature
{
    private const string KeyPrefix = "BOR-Admin-ECDSA|";

    /// <summary>
    ///     Public key of the admins (SubjectPublicKeyInfo, Base64), written in the log of an admin when the mod loads.
    ///     Empty: no request of another player is accepted.
    /// </summary>
    private const string PublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEPFYeGDbxn2W1O7LV0f0uX3zNqEIBk6da26xpZcOZZMW+O8Cxka4x4e+YoLNH6dlcB8V7kumV6Hf541FETyBIKQ==";

    private static ECDsa? _signer;

    /// <summary>
    ///     Makes the private key from the admin key, and writes the public key in the log (to put in <see cref="PublicKey"/>).
    /// </summary>
    /// <param name="adminKey">The admin key of the config, already recognized.</param>
    public static void Initialize(string adminKey)
    {
        try
        {
            var d = SHA256.HashData(Encoding.UTF8.GetBytes(KeyPrefix + adminKey));
            _signer = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = d });
            var publicKey = Convert.ToBase64String(_signer.ExportSubjectPublicKeyInfo());
            Info($"[Admin] public key: {publicKey}{(publicKey == PublicKey ? " (the one of the build)" : " (NOT the one of the build)")}");
        }
        catch (Exception e)
        {
            _signer = null;
            Error($"[Admin] the signing key could not be made: {e}");
        }
    }

    /// <summary>
    ///     Signs a challenge of the host and a request.
    /// </summary>
    /// <param name="challenge">The challenge.</param>
    /// <param name="request">The request.</param>
    /// <returns>The signature, or null without the admin key.</returns>
    public static byte[]? Sign(byte[] challenge, string request)
    {
        Info($"[Admin] Signing request \"{request}\", signer ready: {_signer != null}");
        return _signer?.SignData(Message(challenge, request), HashAlgorithmName.SHA256);
    }

    /// <summary>
    ///     Checks the signature of a challenge and a request with the public key of the admins.
    /// </summary>
    /// <param name="challenge">The challenge sent by the host.</param>
    /// <param name="request">The request.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>Whether an admin signed them.</returns>
    public static bool Verify(byte[] challenge, string request, byte[] signature)
    {
        if (PublicKey.Length == 0) return false;

        try
        {
            using var verifier = ECDsa.Create();
            verifier.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey), out _);
            Info($"[Admin] Verifying signature of request \"{request}\": {verifier.VerifyData(Message(challenge, request), signature, HashAlgorithmName.SHA256)}");
            return verifier.VerifyData(Message(challenge, request), signature, HashAlgorithmName.SHA256);
        }
        catch (Exception e)
        {
            Warning($"[Admin] signature not checked: {e.Message}");
            return false;
        }
    }

    private static byte[] Message(byte[] challenge, string request) => [.. challenge, .. Encoding.UTF8.GetBytes(request)];
}
