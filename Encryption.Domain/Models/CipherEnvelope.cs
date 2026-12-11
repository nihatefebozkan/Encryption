using Encryption.Domain.Enums;

namespace Encryption.Domain.Models;

/// <summary>
/// Kendini tanıtan şifreli metin:
///
///   [ sürüm 1B | yöntem no 1B | yönteme özel içerik ]
///
/// Çözerken yöntem seçmeye gerek kalmaz; ilk iki bayt hangi yöntemin
/// kullanıldığını söyler. Başlık mühre dahil edilir, yani biri yöntem
/// numarasını değiştirirse çözme reddedilir.
/// </summary>
public static class CipherEnvelope
{
    public const byte CurrentVersion = 1;
    public const int HeaderSize = 2;

    public static byte[] Header(CipherAlgorithm algorithm) => [CurrentVersion, (byte)algorithm];

    /// <summary>Başlığı okur ve doğrular; yöntemi ve içeriği döndürür.</summary>
    public static (CipherAlgorithm Algorithm, byte[] Payload) Unwrap(ReadOnlySpan<byte> data)
    {
        var algorithm = Peek(data);
        return (algorithm, data[HeaderSize..].ToArray());
    }

    /// <summary>Sadece hangi yöntemin kullanıldığına bakar.</summary>
    public static CipherAlgorithm Peek(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize)
            throw new ArgumentException("Şifreli metin çok kısa; başlık bile sığmıyor.");
        if (data[0] != CurrentVersion)
            throw new ArgumentException($"Bilinmeyen biçim sürümü: {data[0]}. Bu şifreli metin bu programla üretilmemiş olabilir.");

        var algorithm = (CipherAlgorithm)data[1];
        if (!Enum.IsDefined(algorithm))
            throw new ArgumentException($"Bilinmeyen yöntem numarası: {data[1]}.");
        return algorithm;
    }
}
