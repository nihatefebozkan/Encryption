namespace Encryption.Core.Helpers;

/// <summary>Zarfın onaltılık (hex) gösterimi: arayüzle paylaşılan tek biçim.</summary>
public static class HexHelper
{
    public static string ToHex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes);

    /// <summary>
    /// Boşlukları ve satır sonlarını atıp çözer. Hex olmayan karakterde
    /// <see cref="FormatException"/> fırlatır; middleware bunu 400'e çevirir.
    /// </summary>
    public static byte[] FromHex(string? hex) =>
        Convert.FromHexString(new string((hex ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()));
}
