using System.Security.Cryptography;
using System.Text;

namespace Studio.Updates;

// Channel-independent release authenticity. The owner generates the key pair outside the
// repository with scripts/New-SigningKey.ps1 and pastes the public key below; every release
// then ships SHA256SUMS.txt plus a SHA256SUMS.txt.sig made by scripts/Sign-Release.ps1.
// While the constant is empty the updater keeps the current behavior: HTTPS transport plus
// the GitHub-provided asset digest. When it is filled in, a valid signature is mandatory and
// a missing or invalid one rejects the update.
internal static class ReleaseSigning
{
    // ECDSA P-256 public key in PEM. Set by the owner on 2026-12-24: signatures are mandatory.
    // Installed copies reject anything not signed by its private key, so never replace it lightly.
    internal const string PublicKeyPem = "-----BEGIN PUBLIC KEY-----\n" +
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEip7EplxZZfFYHgTgL9tv9QuXtjzw0OFBAnSskzGE\n" +
        "iKEWpEeGbBHRLM0ei1COc0OQREhizAKSFQsZDEuRwHjfHA==\n" +
        "-----END PUBLIC KEY-----\n";

    internal static bool Required => PublicKeyPem.Length > 0;

    // ECDSA P-256 over SHA-256; the signature file holds the 64 raw bytes r||s
    // (IEEE P1363) that .NET writes by default, not the DER of other tools.
    internal static bool Verify(byte[] sums, byte[] signature, string publicKeyPem)
    {
        if (sums.Length is 0 or > 256 * 1024 || signature.Length is 0 or > 1024) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKeyPem);
            return key.VerifyData(sums, signature, HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException or NotSupportedException or PlatformNotSupportedException) { return false; }
    }

    // A SHA256SUMS line is "<64 hex>  <file name>". The signed manifest must bind the exact
    // package name and the digest the client already verified against the download.
    internal static bool SumsCover(byte[] sums, string fileName, string digestHex)
    {
        if (sums.Length == 0) return false;
        foreach (string raw in Encoding.UTF8.GetString(sums).Split('\n'))
        {
            var line = raw.TrimEnd('\r', ' ');
            if (line.Length < 66 || line[64] != ' ' || line[65] != ' ') continue;
            if (!line[..64].Equals(digestHex, StringComparison.OrdinalIgnoreCase)) continue;
            if (line[66..].Equals(fileName, StringComparison.Ordinal)) return true;
        }
        return false;
    }
}
