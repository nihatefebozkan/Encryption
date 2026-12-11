namespace Encryption.Domain.Enums;

/// <summary>
/// "NIST Standartları" modülünde canlı gösterilen algoritmalar.
/// Telde (JSON, adres) küçük harfli anahtarla taşınır: <see cref="NistAlgorithmExtensions.ToWireValue"/>.
///
/// Bu numaralar zarfa yazılmaz; <see cref="CipherAlgorithm"/> ile karıştırılmamalı.
/// </summary>
public enum NistAlgorithm
{
    MlKem = 1,       // FIPS 203
    MlDsa = 2,       // FIPS 204
    SlhDsa = 3,      // FIPS 205
    AesGcm = 4,      // FIPS 197 + SP 800-38D
    HmacSha256 = 5,  // FIPS 198-1 + FIPS 180-4
    Argon2id = 6,    // RFC 9106 — NIST standardı DEĞİL; karşılaştırma için
}

public static class NistAlgorithmExtensions
{
    private static readonly Dictionary<NistAlgorithm, string> Wire = new()
    {
        [NistAlgorithm.MlKem] = "ml-kem",
        [NistAlgorithm.MlDsa] = "ml-dsa",
        [NistAlgorithm.SlhDsa] = "slh-dsa",
        [NistAlgorithm.AesGcm] = "aes-gcm",
        [NistAlgorithm.HmacSha256] = "hmac-sha256",
        [NistAlgorithm.Argon2id] = "argon2id",
    };

    public static string ToWireValue(this NistAlgorithm algorithm) => Wire[algorithm];

    public static bool TryParseWire(string? value, out NistAlgorithm algorithm)
    {
        foreach (var (key, wire) in Wire)
        {
            if (string.Equals(wire, value?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                algorithm = key;
                return true;
            }
        }

        algorithm = default;
        return false;
    }
}
