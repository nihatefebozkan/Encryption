namespace Encryption.Domain.Enums;

/// <summary>
/// Yöntem ailesi: arayüz menüyü buna göre gruplar.
/// Telde (JSON) küçük harfle taşınır; karşılığı <see cref="CipherFamilyExtensions.ToWireValue"/>.
/// </summary>
public enum CipherFamily
{
    Unknown = 0,
    Password = 1,
    Classic = 2,
    KeyPair = 3,
}

public static class CipherFamilyExtensions
{
    /// <summary>Arayüzün beklediği değer: "password" | "classic" | "keypair" | "?".</summary>
    public static string ToWireValue(this CipherFamily family) => family switch
    {
        CipherFamily.Password => "password",
        CipherFamily.Classic => "classic",
        CipherFamily.KeyPair => "keypair",
        _ => "?",
    };
}
