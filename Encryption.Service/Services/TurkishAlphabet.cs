namespace Encryption.Service.Services;

/// <summary>
/// 29 harfli Türk alfabesi. Sezar ve Vigenère bu alfabe üzerinde "kaydırma" yapar.
/// Büyük ve küçük harfler aynı sırada tutulur; böylece i/İ ve ı/I doğru eşleşir.
/// Alfabede olmayan karakterler (boşluk, rakam, noktalama, q/w/x) olduğu gibi kalır.
/// </summary>
public static class TurkishAlphabet
{
    public const string Upper = "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";
    public const string Lower = "abcçdefgğhıijklmnoöprsştuüvyz";
    public static int Size => Upper.Length;   // 29

    /// <summary>
    /// Türkçe metinlerde harflerin yaklaşık görülme sıklığı (%). Kaynak: yaygın
    /// Türkçe derlem sayımları; değerler yuvarlanmıştır, sadece eğitim içindir.
    /// Sıra <see cref="Lower"/> ile aynıdır.
    /// </summary>
    public static readonly double[] Frequency =
    [
        11.92, 2.84, 0.96, 1.15, 4.71, 8.91, 0.46, 1.25, 1.12, 1.13,   // a b c ç d e f g ğ h
         5.12, 8.60, 0.03, 4.68, 5.75, 3.75, 7.49, 2.48, 0.78, 0.79,   // ı i j k l m n o ö p
         6.95, 3.01, 1.78, 3.01, 3.23, 1.97, 0.96, 3.34, 1.50,         // r s ş t u ü v y z
    ];

    /// <summary>Harfin alfabedeki sırası (0–28) ve büyük harf olup olmadığı; harf değilse -1.</summary>
    public static (int Index, bool IsUpper) Find(char c)
    {
        int i = Upper.IndexOf(c);
        if (i >= 0) return (i, true);
        i = Lower.IndexOf(c);
        return (i, false);
    }

    /// <summary>Harfi alfabede <paramref name="shift"/> kadar kaydırır (negatif = geri).</summary>
    public static char Shift(char c, int shift)
    {
        var (index, isUpper) = Find(c);
        if (index < 0) return c;
        int n = ((index + shift) % Size + Size) % Size;
        return isUpper ? Upper[n] : Lower[n];
    }

    /// <summary>Metindeki her harfin kaç kez geçtiği (büyük/küçük birleştirilir).</summary>
    public static int[] Count(string text)
    {
        var counts = new int[Size];
        foreach (char c in text)
        {
            int i = Find(c).Index;
            if (i >= 0) counts[i]++;
        }
        return counts;
    }

    /// <summary>
    /// Ki-kare puanı: metnin harf dağılımı Türkçeye ne kadar benziyor?
    /// Düşük puan = Türkçeye çok benziyor.
    /// </summary>
    public static double ChiSquared(string text)
    {
        int[] counts = Count(text);
        int total = counts.Sum();
        if (total == 0) return double.MaxValue;
        double score = 0;
        for (int i = 0; i < Size; i++)
        {
            double expected = total * Frequency[i] / 100.0;
            if (expected > 0) score += Math.Pow(counts[i] - expected, 2) / expected;
        }
        return score;
    }
}
