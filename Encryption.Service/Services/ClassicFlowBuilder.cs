using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

/// <summary>Klasik şifrelerin akış verisi: harf tablosu, sıklıklar, kaba kuvvet denemeleri.</summary>
public sealed class ClassicFlowBuilder : IClassicFlowBuilder
{
    private const int MaxTrace = 80;   // harf tablosunda gösterilecek en fazla karakter

    public object Build(IClassicCipher cipher, string key, string input, string output, bool decrypt)
    {
        string plain = decrypt ? output : input, encrypted = decrypt ? input : output;
        bool isCaesar = cipher is CaesarCipher;
        int[] shifts = isCaesar ? [CaesarCipher.ParseShift(key)] : VigenereCipher.ParseKey(key);

        var trace = VigenereCipher.Trace(input, shifts, decrypt ? -1 : 1)
            .Take(MaxTrace)
            .Select(t => new { input = t.In.ToString(), keyLetter = t.KeyLetter.ToString(), shift = t.Shift, output = t.Out.ToString() });

        return new
        {
            family = "classic",
            algorithm = cipher.Algorithm.ToString(),
            name = cipher.DisplayName,
            alphabet = TurkishAlphabet.Upper,
            shifts,
            keyLetters = string.Concat(shifts.Select(s => TurkishAlphabet.Upper[s])),
            caesarRow = isCaesar ? CaesarCipher.Apply(TurkishAlphabet.Upper, shifts[0]) : null,
            trace,
            letters = TurkishAlphabet.Count(input).Sum(),
            freqPlain = Percent(plain),
            freqCipher = Percent(encrypted),
            freqTurkish = TurkishAlphabet.Frequency,
            brute = isCaesar
                ? CaesarCipher.BruteForce(encrypted).Select((b, i) => new
                  {
                      rank = i + 1,
                      shift = b.Shift,
                      keyLetter = TurkishAlphabet.Upper[b.Shift].ToString(),
                      candidate = b.Candidate.Length > 90 ? b.Candidate[..90] + "…" : b.Candidate,
                      score = Math.Round(b.Score, 1)
                  }).ToList<object>()
                : null
        };
    }

    private static double[] Percent(string text)
    {
        int[] c = TurkishAlphabet.Count(text);
        int total = Math.Max(c.Sum(), 1);
        return c.Select(n => Math.Round(100.0 * n / total, 2)).ToArray();
    }
}
