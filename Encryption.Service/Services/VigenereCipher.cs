using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// Vigenère şifresi: Sezar'ın gelişmiş hâli. Kaydırma miktarı sabit değildir;
/// anahtar kelimenin harfleri sırayla kullanılır (A = 0, B = 1, …) ve kelime
/// bitince başa dönülür. Anahtar sadece metindeki harflerde ilerler.
///
///   metin:   M E R H A B A
///   anahtar: K E D İ K E D   (anahtar "KEDİ")
///
/// 300 yıl kırılamaz sanıldı; anahtar uzunluğu bulunursa metin, her biri ayrı
/// bir Sezar olan parçalara bölünür ve harf sıklığıyla kırılır.
/// GÜVENLİ DEĞİLDİR, sadece eğitim içindir.
/// </summary>
public sealed class VigenereCipher : IClassicCipher
{
    public CipherAlgorithm Algorithm => CipherAlgorithm.Vigenere;
    public string DisplayName => "Vigenère (tarihî)";

    public string Encrypt(string key, string text) => Apply(text, ParseKey(key), +1);
    public string Decrypt(string key, string text) => Apply(text, ParseKey(key), -1);

    /// <summary>Anahtar kelimedeki her harfin kaydırma miktarı. Harf olmayanlar atlanır.</summary>
    public static int[] ParseKey(string key)
    {
        int[] shifts = (key ?? "").Select(c => TurkishAlphabet.Find(c).Index).Where(i => i >= 0).ToArray();
        if (shifts.Length == 0)
            throw new EncryptionException(ErrorCodes.InvalidVigenereKey, "The Vigenere key must be a word containing at least one letter.", 400);
        if (shifts.All(s => s == 0))
            throw new EncryptionException(ErrorCodes.IdentityVigenereKey, "The key cannot consist only of A letters; A does not shift, so the text stays unchanged.", 400);
        return shifts;
    }

    /// <summary>Her harfin hangi anahtar harfiyle kaç kaydırıldığını da döndürür (eğitim ekranı için).</summary>
    public static IEnumerable<(char In, char KeyLetter, int Shift, char Out)> Trace(string text, int[] shifts, int direction)
    {
        int k = 0;
        foreach (char c in text)
        {
            if (TurkishAlphabet.Find(c).Index < 0) { yield return (c, ' ', 0, c); continue; }
            int s = shifts[k % shifts.Length];
            k++;
            yield return (c, TurkishAlphabet.Upper[s], s, TurkishAlphabet.Shift(c, direction * s));
        }
    }

    private static string Apply(string text, int[] shifts, int direction) =>
        string.Concat(Trace(text, shifts, direction).Select(t => t.Out));
}
