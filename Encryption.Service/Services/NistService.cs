// ML-KEM'in, ML-DSA'nın ve SLH-DSA'nın kendisi kesinleşti (FIPS 203/204/205); ama .NET'te
// MLDsa ve SlhDsa sınıfları ile bazı anahtar dışa aktarma fonksiyonları hâlâ "deneysel"
// (SYSLIB5006) işaretli. Bilerek ve sadece bu dosyada kapatıyoruz.
#pragma warning disable SYSLIB5006

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Exceptions;
using Encryption.Core.Helpers;
using Encryption.Core.Rules.Business;
using Encryption.Domain.Dtos;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

/// <summary>
/// "NIST Standartları" modülü. Her algoritma aynı düzende çalışır:
///
///   gönderen üretir ──► (saldırgan isterse bir parçayı bozar) ──► alıcı doğrular
///
/// Anahtarlar her istekte yeniden üretilir, cevaptan sonra atılır; hiçbiri saklanmaz.
/// Gizli değerler (ortak sır, türetilen anahtar) ekrana çıplak yazılmaz, yalnızca
/// parmak izleri (SHA-256'nın ilk 8 baytı) gösterilir: iki tarafın aynı değere
/// ulaştığını görmek için bu yeterli.
/// </summary>
public class NistService(
    ILogger<NistService> logger,
    IHttpContextAccessor httpContextAccessor) : INistService
{
    // Her algoritmanın bozulabilecek parçaları; "none" = dokunma.
    private static readonly Dictionary<NistAlgorithm, string[]> TamperTargets = new()
    {
        [NistAlgorithm.MlKem] = ["none", "capsule"],
        [NistAlgorithm.MlDsa] = ["none", "text", "signature"],
        [NistAlgorithm.SlhDsa] = ["none", "text", "signature"],
        [NistAlgorithm.AesGcm] = ["none", "ciphertext", "tag"],
        [NistAlgorithm.HmacSha256] = ["none", "text", "tag"],
        [NistAlgorithm.Argon2id] = ["none", "password", "salt"],
    };

    private static readonly Dictionary<NistAlgorithm, string[]> Variants = new()
    {
        [NistAlgorithm.SlhDsa] = ["128s", "128f"],
    };

    /// <summary>OWASP'ın PBKDF2-HMAC-SHA256 için önerdiği tekrar sayısı (karşılaştırma için).</summary>
    public const int Pbkdf2Iterations = 600_000;

    public Task<List<NistStandardDto>> GetAll()
    {
        return MethodExecutor.ExecuteAsync<List<NistStandardDto>>(
            () => Task.FromResult(new List<NistStandardDto>
            {
                Card(NistAlgorithm.MlKem, "ML-KEM-768", "FIPS 203", isNist: true, quantumSafe: true, MLKem.IsSupported),
                Card(NistAlgorithm.MlDsa, "ML-DSA-65", "FIPS 204", isNist: true, quantumSafe: true, MLDsa.IsSupported),
                Card(NistAlgorithm.SlhDsa, "SLH-DSA-SHA2-128", "FIPS 205", isNist: true, quantumSafe: true, SlhDsa.IsSupported),
                Card(NistAlgorithm.AesGcm, "AES-256-GCM", "FIPS 197 + SP 800-38D", isNist: true, quantumSafe: true, AesGcm.IsSupported),
                Card(NistAlgorithm.HmacSha256, "HMAC-SHA256", "FIPS 198-1 + FIPS 180-4", isNist: true, quantumSafe: true, available: true),
                Card(NistAlgorithm.Argon2id, "Argon2id", "RFC 9106", isNist: false, quantumSafe: true, available: true),
            }), logger, httpContextAccessor, nameof(GetAll));
    }

    public Task<NistRunResponseDto> Run(NistRunRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<NistRunResponseDto>(
            () =>
            {
                var algorithm = NistRules.EnsureAlgorithmKnown(dto.Algorithm);
                // ML-KEM metin almaz: yalnızca iki taraf arasında ortak bir sır üretir.
                string text = algorithm == NistAlgorithm.MlKem ? string.Empty : NistRules.EnsureText(dto.Text);
                string tamper = NistRules.EnsureTamperTarget(dto.Tamper, TamperTargets[algorithm]);
                string variant = NistRules.EnsureVariant(dto.Variant, Variants.GetValueOrDefault(algorithm, []));

                var result = algorithm switch
                {
                    NistAlgorithm.MlKem => RunMlKem(tamper),
                    NistAlgorithm.MlDsa => RunMlDsa(text, tamper),
                    NistAlgorithm.SlhDsa => RunSlhDsa(text, tamper, variant),
                    NistAlgorithm.AesGcm => RunAesGcm(text, tamper),
                    NistAlgorithm.HmacSha256 => RunHmac(text, tamper),
                    NistAlgorithm.Argon2id => RunArgon2id(text, tamper),
                    _ => throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown NIST algorithm: {algorithm}.", 400)
                };

                return Task.FromResult(result);

            }, logger, httpContextAccessor, nameof(Run));
    }

    // ── FIPS 203 · ML-KEM ───────────────────────────────────────────
    //  Alıcı anahtar çifti üretir. Gönderen alıcının AÇIK anahtarıyla kapsüller:
    //  bir ortak sır (kendisinde kalır) ve bir kapsül (alıcıya gider) çıkar.
    //  Alıcı kapsülü GİZLİ anahtarıyla açar ve aynı ortak sırra ulaşır.
    private static NistRunResponseDto RunMlKem(string tamper)
    {
        EnsureSupported(MLKem.IsSupported, "ML-KEM");
        var p = MLKemAlgorithm.MLKem768;
        var sw = Stopwatch.StartNew();

        using var receiver = MLKem.GenerateKey(p);
        double keygenMs = Lap(sw);

        byte[] publicKey = receiver.ExportEncapsulationKey();
        using var senderView = MLKem.ImportEncapsulationKey(p, publicKey);
        sw.Restart();
        senderView.Encapsulate(out byte[] capsule, out byte[] senderSecret);
        double encapsMs = Lap(sw);

        byte[] received = (byte[])capsule.Clone();
        if (tamper == "capsule") received[received.Length / 2] ^= 0x01;

        // ML-KEM bozuk kapsülde hata VERMEZ ("örtük reddetme"): sessizce başka bir sır üretir.
        sw.Restart();
        byte[] receiverSecret = receiver.Decapsulate(received);
        double decapsMs = Lap(sw);

        bool same = CryptographicOperations.FixedTimeEquals(senderSecret, receiverSecret);

        var response = new NistRunResponseDto(
            NistAlgorithm.MlKem.ToWireValue(), p.Name, same, tamper,
            [
                Hex("publicKey", publicKey),
                Hex("capsule", capsule),
                Fingerprint("senderSecret", senderSecret),
                Fingerprint("receiverSecret", receiverSecret),
                Bool("secretsMatch", same),
            ],
            [
                Size("publicKey", p.EncapsulationKeySizeInBytes),
                Size("privateKey", p.DecapsulationKeySizeInBytes),
                Size("capsule", p.CiphertextSizeInBytes),
                Size("sharedSecret", p.SharedSecretSizeInBytes),
            ],
            [Time("keygen", keygenMs), Time("encapsulate", encapsMs), Time("decapsulate", decapsMs)]);

        CryptographicOperations.ZeroMemory(senderSecret);
        CryptographicOperations.ZeroMemory(receiverSecret);
        return response;
    }

    // ── FIPS 204 · ML-DSA ───────────────────────────────────────────
    //  Gönderen metni GİZLİ anahtarıyla imzalar. Alıcı, gönderenin AÇIK
    //  anahtarıyla imzayı doğrular: metin ya da imza tek bit değişse reddedilir.
    private static NistRunResponseDto RunMlDsa(string text, string tamper)
    {
        EnsureSupported(MLDsa.IsSupported, "ML-DSA");
        var p = MLDsaAlgorithm.MLDsa65;
        var sw = Stopwatch.StartNew();

        using var signer = MLDsa.GenerateKey(p);
        double keygenMs = Lap(sw);

        byte[] message = Encoding.UTF8.GetBytes(text);
        sw.Restart();
        byte[] signature = signer.SignData(message);
        double signMs = Lap(sw);

        var (receivedText, receivedSignature) = TamperSigned(text, signature, tamper);

        byte[] publicKey = signer.ExportMLDsaPublicKey();
        using var verifier = MLDsa.ImportMLDsaPublicKey(p, publicKey);
        sw.Restart();
        bool ok = verifier.VerifyData(Encoding.UTF8.GetBytes(receivedText), receivedSignature);
        double verifyMs = Lap(sw);

        return new NistRunResponseDto(
            NistAlgorithm.MlDsa.ToWireValue(), p.Name, ok, tamper,
            [
                Text("message", text),
                Hex("signature", signature),
                Text("receivedMessage", receivedText),
                Hex("publicKey", publicKey),
                Bool("signatureValid", ok),
            ],
            [
                Size("publicKey", p.PublicKeySizeInBytes),
                Size("privateKey", p.PrivateKeySizeInBytes),
                Size("signature", p.SignatureSizeInBytes),
                Size("message", message.Length),
            ],
            [Time("keygen", keygenMs), Time("sign", signMs), Time("verify", verifyMs)]);
    }

    // ── FIPS 205 · SLH-DSA ──────────────────────────────────────────
    //  ML-DSA ile aynı iş, farklı matematik: yalnızca hash fonksiyonlarına dayanır.
    //  "s" küçük imza / yavaş imzalama, "f" hızlı imzalama / büyük imza.
    private static NistRunResponseDto RunSlhDsa(string text, string tamper, string variant)
    {
        EnsureSupported(SlhDsa.IsSupported, "SLH-DSA");
        var p = variant == "128f" ? SlhDsaAlgorithm.SlhDsaSha2_128f : SlhDsaAlgorithm.SlhDsaSha2_128s;
        var sw = Stopwatch.StartNew();

        using var signer = SlhDsa.GenerateKey(p);
        double keygenMs = Lap(sw);

        byte[] message = Encoding.UTF8.GetBytes(text);
        sw.Restart();
        byte[] signature = signer.SignData(message);
        double signMs = Lap(sw);

        var (receivedText, receivedSignature) = TamperSigned(text, signature, tamper);

        byte[] publicKey = signer.ExportSlhDsaPublicKey();
        using var verifier = SlhDsa.ImportSlhDsaPublicKey(p, publicKey);
        sw.Restart();
        bool ok = verifier.VerifyData(Encoding.UTF8.GetBytes(receivedText), receivedSignature);
        double verifyMs = Lap(sw);

        return new NistRunResponseDto(
            NistAlgorithm.SlhDsa.ToWireValue(), p.Name, ok, tamper,
            [
                Text("message", text),
                Hex("signature", signature),
                Text("receivedMessage", receivedText),
                Hex("publicKey", publicKey),
                Bool("signatureValid", ok),
            ],
            [
                Size("publicKey", p.PublicKeySizeInBytes),
                Size("privateKey", p.PrivateKeySizeInBytes),
                Size("signature", p.SignatureSizeInBytes),
                Size("message", message.Length),
            ],
            [Time("keygen", keygenMs), Time("sign", signMs), Time("verify", verifyMs)]);
    }

    // ── FIPS 197 + SP 800-38D · AES-256-GCM ─────────────────────────
    //  Tek adımda şifreler ve mühürler. Alıcı önce mührü kontrol eder;
    //  tutmazsa tek bayt bile çözmez.
    private static NistRunResponseDto RunAesGcm(string text, string tamper)
    {
        EnsureSupported(AesGcm.IsSupported, "AES-GCM");
        byte[] key = RandomNumberGenerator.GetBytes(32);
        byte[] nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        byte[] plaintext = Encoding.UTF8.GetBytes(text);
        byte[] ciphertext = new byte[plaintext.Length];
        byte[] tag = new byte[AesGcm.TagByteSizes.MaxSize];

        try
        {
            var sw = Stopwatch.StartNew();
            using (var aes = new AesGcm(key, tag.Length))
                aes.Encrypt(nonce, plaintext, ciphertext, tag);
            double encryptMs = Lap(sw);

            byte[] receivedCt = (byte[])ciphertext.Clone();
            byte[] receivedTag = (byte[])tag.Clone();
            if (tamper == "ciphertext") receivedCt[0] ^= 0x01;
            if (tamper == "tag") receivedTag[0] ^= 0x01;

            byte[] decrypted = new byte[receivedCt.Length];
            bool ok;
            sw.Restart();
            try
            {
                using var aes = new AesGcm(key, tag.Length);
                aes.Decrypt(nonce, receivedCt, receivedTag, decrypted);
                ok = true;
            }
            catch (AuthenticationTagMismatchException)
            {
                ok = false;
                CryptographicOperations.ZeroMemory(decrypted);
            }
            double decryptMs = Lap(sw);

            return new NistRunResponseDto(
                NistAlgorithm.AesGcm.ToWireValue(), "AES-256-GCM", ok, tamper,
                [
                    Text("message", text),
                    Hex("nonce", nonce),
                    Hex("ciphertext", ciphertext),
                    Hex("tag", tag),
                    Bool("tagValid", ok),
                    Text("decrypted", ok ? Encoding.UTF8.GetString(decrypted) : string.Empty),
                ],
                [
                    Size("key", key.Length),
                    Size("nonce", nonce.Length),
                    Size("tag", tag.Length),
                    Size("ciphertext", ciphertext.Length),
                ],
                [Time("encrypt", encryptMs), Time("decrypt", decryptMs)]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    // ── FIPS 198-1 · HMAC-SHA256 ────────────────────────────────────
    //  Ortak anahtarı bilen iki taraf arasında mühür. Alıcı mührü yeniden
    //  hesaplar ve sabit sürede karşılaştırır.
    private static NistRunResponseDto RunHmac(string text, string tamper)
    {
        byte[] key = RandomNumberGenerator.GetBytes(32);
        try
        {
            var sw = Stopwatch.StartNew();
            byte[] tag = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(text));
            double signMs = Lap(sw);

            string receivedText = tamper == "text" ? ChangeOneLetter(text) : text;
            byte[] receivedTag = (byte[])tag.Clone();
            if (tamper == "tag") receivedTag[0] ^= 0x01;

            sw.Restart();
            byte[] recomputed = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(receivedText));
            bool ok = CryptographicOperations.FixedTimeEquals(recomputed, receivedTag);
            double verifyMs = Lap(sw);

            return new NistRunResponseDto(
                NistAlgorithm.HmacSha256.ToWireValue(), "HMAC-SHA256", ok, tamper,
                [
                    Text("message", text),
                    Hex("tag", tag),
                    Text("receivedMessage", receivedText),
                    Hex("receivedTag", receivedTag),
                    Hex("recomputedTag", recomputed),
                    Bool("tagValid", ok),
                ],
                [Size("key", key.Length), Size("tag", tag.Length)],
                [Time("sign", signMs), Time("verify", verifyMs)]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    // ── RFC 9106 · Argon2id (NIST standardı değil) ──────────────────
    //  Aynı parola + aynı tuz → aynı anahtar. Parola ya da tuz tek bit
    //  değişirse bambaşka bir anahtar çıkar. Karşılaştırma için NIST'in
    //  önerdiği PBKDF2 (SP 800-132) de aynı parolayla ölçülür.
    private static NistRunResponseDto RunArgon2id(string password, string tamper)
    {
        byte[] salt = PasswordKey.NewSalt();
        var sw = Stopwatch.StartNew();
        byte[] first = PasswordKey.DeriveBytes(password, salt, 32);
        double argonMs = Lap(sw);

        string secondPassword = tamper == "password" ? ChangeOneLetter(password) : password;
        byte[] secondSalt = (byte[])salt.Clone();
        if (tamper == "salt") secondSalt[0] ^= 0x01;
        byte[] second = PasswordKey.DeriveBytes(secondPassword, secondSalt, 32);
        bool same = CryptographicOperations.FixedTimeEquals(first, second);

        sw.Restart();
        byte[] pbkdf2 = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, 32);
        double pbkdf2Ms = Lap(sw);

        var response = new NistRunResponseDto(
            NistAlgorithm.Argon2id.ToWireValue(),
            $"Argon2id m={PasswordKey.MemoryKiB / 1024} MiB, t={PasswordKey.Iterations}, p={PasswordKey.Parallelism}",
            same, tamper,
            [
                Hex("salt", salt),
                Fingerprint("firstKey", first),
                Fingerprint("secondKey", second),
                Bool("keysMatch", same),
            ],
            [Size("salt", salt.Length), Size("derivedKey", first.Length), Size("memory", PasswordKey.MemoryKiB * 1024)],
            [Time("argon2id", argonMs), Time("pbkdf2", pbkdf2Ms)]);

        CryptographicOperations.ZeroMemory(first);
        CryptographicOperations.ZeroMemory(second);
        CryptographicOperations.ZeroMemory(pbkdf2);
        return response;
    }

    // ── Yardımcılar ─────────────────────────────────────────────────

    private static NistStandardDto Card(NistAlgorithm algorithm, string name, string standard,
        bool isNist, bool quantumSafe, bool available) =>
        new(algorithm.ToWireValue(), name, standard, isNist, quantumSafe, available,
            Variants.GetValueOrDefault(algorithm, []), TamperTargets[algorithm]);

    /// <summary>İmzalı mesajda saldırganın yapabileceği iki şey: metni ya da imzayı değiştirmek.</summary>
    private static (string Text, byte[] Signature) TamperSigned(string text, byte[] signature, string tamper)
    {
        byte[] received = (byte[])signature.Clone();
        if (tamper == "signature") received[received.Length / 2] ^= 0x01;
        return (tamper == "text" ? ChangeOneLetter(text) : text, received);
    }

    /// <summary>Metnin ilk harfini bir sonrakine çevirir ("Merhaba" → "Nerhaba"): göze zor görünen, küçük bir değişiklik.</summary>
    private static string ChangeOneLetter(string text)
    {
        char first = text[0];
        char changed = first == char.MaxValue ? (char)(first - 1) : (char)(first + 1);
        return changed + text[1..];
    }

    private static void EnsureSupported(bool supported, string name)
    {
        if (!supported)
            throw new EncryptionException(ErrorCodes.AlgorithmUnavailable,
                $"{name} is not supported by this operating system.", 400);
    }

    private static double Lap(Stopwatch sw) => Math.Round(sw.Elapsed.TotalMilliseconds, 3);

    private static string FingerprintOf(ReadOnlySpan<byte> secret) =>
        string.Join(":", Convert.ToHexString(SHA256.HashData(secret))[..16].Chunk(2).Select(c => new string(c)));

    private static NistValueDto Hex(string key, byte[] value) => new(key, Convert.ToHexString(value), "hex");
    private static NistValueDto Text(string key, string value) => new(key, value, "text");
    private static NistValueDto Fingerprint(string key, byte[] secret) => new(key, FingerprintOf(secret), "fingerprint");
    private static NistValueDto Bool(string key, bool value) => new(key, value ? "true" : "false", "bool");
    private static NistMeasureDto Size(string key, int bytes) => new(key, bytes);
    private static NistMeasureDto Time(string key, double ms) => new(key, ms);
}
