using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// Sezar şifresi: her harf alfabede sabit sayıda ileri kaydırılır.
/// Anahtar 1–28 arası bir sayı ya da tek bir harftir (A = 0, B = 1, …).
/// GÜVENLİ DEĞİLDİR: yalnızca 28 olası anahtar vardır, hepsi anında denenir.
/// </summary>
public sealed class CaesarCipher : IClassicCipher
{
    public CipherAlgorithm Algorithm => CipherAlgorithm.Caesar;
    public string DisplayName => "Sezar (tarihî)";

    public string Encrypt(string key, string text) => Apply(text, ParseShift(key));
    public string Decrypt(string key, string text) => Apply(text, -ParseShift(key));

    public static string Apply(string text, int shift) =>
        string.Concat(text.Select(c => TurkishAlphabet.Shift(c, shift)));

    /// <summary>"3" → 3, "D" → 3. Geçersizse anlaşılır bir hata verir.</summary>
    public static int ParseShift(string key)
    {
        key = (key ?? "").Trim();
        if (int.TryParse(key, out int n))
        {
            if (n is < 1 or > 28) throw new EncryptionException(ErrorCodes.InvalidCaesarKey, "The Caesar key must be a number between 1 and 28.", 400);
            return n;
        }
        if (key.Length == 1 && TurkishAlphabet.Find(key[0]).Index is int i and > 0)
            return i;
        throw new EncryptionException(ErrorCodes.InvalidCaesarKey, "The Caesar key must be a number between 1 and 28, or a single letter.", 400);
    }

    /// <summary>
    /// Saldırı: 28 anahtarın hepsini dene, her sonucu Türkçeye benzerliğine göre puanla.
    /// En düşük ki-kare puanlı aday büyük ihtimalle doğru metindir.
    /// </summary>
    public static IReadOnlyList<(int Shift, string Candidate, double Score)> BruteForce(string ciphertext) =>
        Enumerable.Range(1, TurkishAlphabet.Size - 1)
            .Select(s => { string c = Apply(ciphertext, -s); return (s, c, TurkishAlphabet.ChiSquared(c)); })
            .OrderBy(x => x.Item3)
            .ToList();
}
