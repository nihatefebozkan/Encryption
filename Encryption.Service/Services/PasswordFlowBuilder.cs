using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using Encryption.Core.Exceptions;
using Encryption.Core.Helpers;
using Encryption.Domain.Interfaces;
using Encryption.Domain.Models;

namespace Encryption.Service.Services;

/// <summary>
/// Akış verisi: her yöntemin yaptığı işin ara değerleri.
/// Anahtarlar, şifreyi yapan sınıfın kendi metoduyla yeniden türetilir (aynı sonuç garanti).
/// Bu veri yalnızca arayüzün akışı çizmesi içindir; dışarıya paylaşılacak tek değer zarftır.
/// </summary>
public sealed class PasswordFlowBuilder : IPasswordFlowBuilder
{
    private const int MaxBlocks = 64;   // ekranda gösterilecek en fazla CTR bloğu
    private const int SaltStart = CipherEnvelope.HeaderSize;
    private const int SaltEnd = SaltStart + PasswordKey.SaltSizeBytes;

    public object Build(IPasswordCipher cipher, string password, byte[] env, byte[] plain)
    {
        byte[] salt = env[SaltStart..SaltEnd];

        var sw = Stopwatch.StartNew();
        return cipher switch
        {
            MyFeistelHmac => BuildFeistel(cipher, password, env, plain, salt, sw),
            AesGcmCipher => BuildAead(cipher, AesGcmCipher.DeriveKey(password, salt), env, plain, salt, sw,
                AesGcmCipher.NonceSizeBytes, AesGcmCipher.TagSizeBytes, "GCM"),
            ChaChaCipher => BuildAead(cipher, ChaChaCipher.DeriveKey(password, salt), env, plain, salt, sw,
                ChaChaCipher.NonceSizeBytes, ChaChaCipher.TagSizeBytes, "Poly1305"),
            _ => throw new EncryptionException(ErrorCodes.FlowNotAvailable, "No flow diagram is available for this algorithm.", 400)
        };
    }

    private static object Kdf(byte[] salt, double ms, params object[] subkeys) => new
    {
        algorithm = PasswordKey.Algorithm,
        memoryMiB = PasswordKey.MemoryKiB / 1024,
        iterations = PasswordKey.Iterations,
        ms = Math.Round(ms),
        saltHex = Convert.ToHexString(salt),
        subkeys
    };

    private static object Part(string label, string kind, ReadOnlySpan<byte> bytes) =>
        new { label, kind, hex = Convert.ToHexString(bytes) };

    // ── Kendi şifremiz: Feistel + CTR + HMAC ─────────────────────────
    private static object BuildFeistel(IPasswordCipher cipher, string password, byte[] env, byte[] plain, byte[] salt, Stopwatch sw)
    {
        static string H(uint v) => v.ToString("X8");

        var (encKey, macKey) = MyFeistelHmac.DeriveKeys(password, salt);
        double ms = sw.Elapsed.TotalMilliseconds;

        int nonceEnd = SaltEnd + CtrMode.NonceSizeBytes;
        uint nonce = BinaryPrimitives.ReadUInt32BigEndian(env.AsSpan(SaltEnd, CtrMode.NonceSizeBytes));
        byte[] encrypted = env[nonceEnd..^MyFeistelHmac.TagSizeBytes];
        var block = new FeistelCipher(encKey);
        uint[] roundKeys = KeySchedule.Expand(encKey);

        // Şifre sınıfının ilk sayaç bloğunda yaptığı 16 tur, aynı parçalarla yeniden izleniyor
        ulong counter0 = (ulong)nonce << 32;
        var (left, right) = BitHelpers.SplitBlock(counter0);
        uint l0 = left, r0 = right;
        var rounds = new List<object>();
        for (int i = 0; i < KeySchedule.Rounds; i++)
        {
            uint k = roundKeys[i];
            uint x = right ^ k;
            uint s = SBox.SubstituteWord(x);
            uint f = RoundFunction.Apply(right, k);
            uint newLeft = right, newRight = left ^ f;
            rounds.Add(new { round = i + 1, l = H(left), r = H(right), k = H(k), x = H(x), s = H(s), f = H(f), newL = H(newLeft), newR = H(newRight) });
            (left, right) = (newLeft, newRight);
        }
        ulong out0 = BitHelpers.JoinBlock(right, left);
        if (out0 != block.EncryptBlock(counter0))
            throw new InvalidOperationException("The flow trace does not match the real cipher output.");

        var blocks = new List<object>();
        Span<byte> ks = stackalloc byte[8];
        for (int i = 0; i * 8 < plain.Length && i < MaxBlocks; i++)
        {
            ulong counter = ((ulong)nonce << 32) | (uint)i;
            BinaryPrimitives.WriteUInt64BigEndian(ks, block.EncryptBlock(counter));
            int len = Math.Min(8, plain.Length - i * 8);
            blocks.Add(new
            {
                index = i,
                counter = counter.ToString("X16"),
                keystream = Convert.ToHexString(ks[..len]),
                plainHex = Convert.ToHexString(plain, i * 8, len),
                plainText = TextHelper.Printable(plain.AsSpan(i * 8, len)),
                cipherHex = Convert.ToHexString(encrypted, i * 8, len)
            });
        }

        // Mührü bir kez daha hesaplayıp zarftakiyle aynı olduğunu göster
        byte[] tag = env[^MyFeistelHmac.TagSizeBytes..];
        bool tagOk = CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(macKey, env.AsSpan(0, env.Length - tag.Length)), tag);

        var result = new
        {
            algorithm = cipher.Algorithm.ToString(),
            name = cipher.DisplayName,
            family = "feistel",
            kdf = Kdf(salt, ms,
                new { label = "Şifreleme anahtarı", info = "MyFeistel v1 enc", bits = encKey.Length * 8, hex = Convert.ToHexString(encKey) },
                new { label = "Mühür anahtarı", info = "MyFeistel v1 mac", bits = macKey.Length * 8, hex = Convert.ToHexString(macKey) }),
            layout = new[]
            {
                Part("sürüm", "hdr", env.AsSpan(0, 1)), Part("yöntem", "hdr", env.AsSpan(1, 1)),
                Part("tuz", "salt", salt), Part("nonce", "nonce", env.AsSpan(SaltEnd, CtrMode.NonceSizeBytes)),
                Part("şifreli metin", "body", encrypted), Part("mühür (HMAC-SHA256)", "tag", tag)
            },
            mac = new { algorithm = "HMAC-SHA256", covers = "sürüm + yöntem + tuz + nonce + şifreli metin", tagHex = Convert.ToHexString(tag), ok = tagOk },
            roundKeys = roundKeys.Select(H),
            nonceHex = H(nonce),
            block0 = new { counter = counter0.ToString("X16"), left0 = H(l0), right0 = H(r0), rounds, output = out0.ToString("X16") },
            blocks,
            sbox = SBox.Table.Select(b => (int)b),
            totalBlocks = (plain.Length + 7) / 8,
            bytes = plain.Length,
            envelopeBytes = env.Length
        };
        CryptographicOperations.ZeroMemory(encKey);
        CryptographicOperations.ZeroMemory(macKey);
        return result;
    }

    // ── AES-256-GCM ve ChaCha20-Poly1305: şifre + mühür tek adımda ─────
    private static object BuildAead(IPasswordCipher cipher, byte[] key, byte[] env, byte[] plain, byte[] salt, Stopwatch sw,
        int nonceSize, int tagSize, string macName)
    {
        double ms = sw.Elapsed.TotalMilliseconds;
        int nonceEnd = SaltEnd + nonceSize;
        bool isAes = cipher is AesGcmCipher;

        var result = new
        {
            algorithm = cipher.Algorithm.ToString(),
            name = cipher.DisplayName,
            family = "aead",
            kdf = Kdf(salt, ms,
                new { label = isAes ? "AES-256 anahtarı" : "ChaCha20 anahtarı", info = isAes ? "AesGcm v1 key" : "ChaCha20Poly1305 v1 key", bits = key.Length * 8, hex = Convert.ToHexString(key) }),
            layout = new[]
            {
                Part("sürüm", "hdr", env.AsSpan(0, 1)), Part("yöntem", "hdr", env.AsSpan(1, 1)),
                Part("tuz", "salt", salt), Part("nonce", "nonce", env.AsSpan(SaltEnd, nonceSize)),
                Part("şifreli metin", "body", env.AsSpan(nonceEnd, env.Length - nonceEnd - tagSize)),
                Part($"mühür ({macName})", "tag", env.AsSpan(env.Length - tagSize))
            },
            aead = new
            {
                engine = isAes ? "AES" : "ChaCha20",
                kind = isAes ? "blok şifre (128 bit blok, 14 tur)" : "akış şifresi (ARX: topla, döndür, XOR; 20 tur)",
                mac = macName,
                nonceBits = nonceSize * 8,
                tagBits = tagSize * 8,
                aadHex = Convert.ToHexString(env.AsSpan(0, SaltEnd))
            },
            bytes = plain.Length,
            totalBlocks = (plain.Length + 7) / 8,
            envelopeBytes = env.Length
        };
        CryptographicOperations.ZeroMemory(key);
        return result;
    }
}
