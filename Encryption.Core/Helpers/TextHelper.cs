using System.Text;

namespace Encryption.Core.Helpers;

public static class TextHelper
{
    /// <summary>Bloktaki byte'ları okunur hâle getirir; UTF-8'in çok byte'lı harfleri '·' görünür.</summary>
    public static string Printable(ReadOnlySpan<byte> bytes)
    {
        var sb = new StringBuilder();
        foreach (byte b in bytes) sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '·');
        return sb.ToString();
    }
}
