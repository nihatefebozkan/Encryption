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
using Encryption.Service.Services.Recipes;

namespace Encryption.Service.Services;

// "Kendi Şifreni Kur": kullanıcı her yuvadan bir parça seçer, sunucu onları
// tek bir zarfta birleştirir (yöntem 9). Ayrıntılar: Recipes/RecipeEngine.cs
//
//   ① anahtar nereden : Argon2id | PBKDF2 | ML-KEM-768 | RSA-3072
//   ② şifre + mühür   : AES-256-GCM | ChaCha20-Poly1305 | kendi Feistel + HMAC
//   ③ imza            : yok | ML-DSA-65 | SLH-DSA-128s | SLH-DSA-128f
//
// Çözerken tarif seçilmez; zarfın içinden okunur. Hiçbir anahtar saklanmaz.
public class RecipeService(
    ILogger<RecipeService> logger,
    IHttpContextAccessor httpContextAccessor) : IRecipeService
{
    public Task<List<RecipeOptionDto>> GetOptions()
    {
        return MethodExecutor.ExecuteAsync<List<RecipeOptionDto>>(
            () =>
            {
                var options = new List<RecipeOptionDto>();

                options.AddRange(RecipeKeySources.All.Select(s => new RecipeOptionDto(
                    "keySource", (byte)s.Id, s.Id.ToString(), s.Name, s.Family, s.QuantumSafe, s.Available, Ready: true, s.Warning)));

                options.AddRange(RecipeCiphers.All.Select(c => new RecipeOptionDto(
                    "cipher", (byte)c.Id, c.Id.ToString(), c.Name, null, c.QuantumSafe, c.Available, Ready: true, c.Warning)));

                options.Add(new RecipeOptionDto("signature", (byte)RecipeSignature.None, nameof(RecipeSignature.None), "—", null, true, true, Ready: true, "noSender"));
                options.AddRange(RecipeSigners.All.Select(s => new RecipeOptionDto(
                    "signature", (byte)s.Id, s.Id.ToString(), s.Name, null, true, s.Available, Ready: true, null)));

                return Task.FromResult(options);

            }, logger, httpContextAccessor, nameof(GetOptions));
    }

    public Task<RecipeDescribeResponseDto> Describe(RecipeDescribeRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<RecipeDescribeResponseDto>(
            () =>
            {
                var selection = Select(dto.Recipe);
                int textBytes = RecipeRules.EnsureTextBytes(dto.TextBytes);
                var layout = RecipeEngine.Preview(selection, textBytes);

                return Task.FromResult(new RecipeDescribeResponseDto(
                    RecipeEngine.Summarize(selection), layout, layout.Sum(p => p.Bytes)));

            }, logger, httpContextAccessor, nameof(Describe));
    }

    public Task<KeyPairResponseDto> GenerateSigningKey(RecipeSigningKeyRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<KeyPairResponseDto>(
            () =>
            {
                var signer = RecipeSigners.Get(RecipeRules.EnsureRealSignature(dto.Signature))!;

                var stopwatch = Stopwatch.StartNew();
                var (publicPem, privatePem, rawPublic) = signer.Generate();
                double ms = stopwatch.Elapsed.TotalMilliseconds;

                // Gizli anahtar sunucuda saklanmaz; yalnızca bu cevapta döner.
                return Task.FromResult(new KeyPairResponseDto(
                    publicPem, privatePem, signer.Name, RecipeSigners.Fingerprint(rawPublic), Math.Round(ms)));

            }, logger, httpContextAccessor, nameof(GenerateSigningKey));
    }

    public Task<RecipeEncryptResponseDto> Encrypt(RecipeEncryptRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<RecipeEncryptResponseDto>(
            () =>
            {
                EncryptionRules.EnsureTextNotEmpty(dto.Text);
                var selection = Select(dto.Recipe);

                string credential = selection.KeySource.Family == "password"
                    ? EncryptionRules.EnsurePasswordProvided(dto.Password)
                    : KeyPairRules.EnsurePublicKeyProvided(dto.PublicKey);
                string? signingKey = selection.Signer is null ? null : RecipeRules.EnsureSigningKeyProvided(dto.SigningKey);

                var stopwatch = Stopwatch.StartNew();
                var result = RecipeEngine.Encrypt(selection, credential, signingKey, Encoding.UTF8.GetBytes(dto.Text));
                double ms = stopwatch.Elapsed.TotalMilliseconds;

                return Task.FromResult(new RecipeEncryptResponseDto(
                    HexHelper.ToHex(result.Envelope),
                    RecipeEngine.Summarize(selection),
                    result.Layout,
                    result.Envelope.Length,
                    Math.Round(ms, 1),
                    ToDto(result.Signature)));

            }, logger, httpContextAccessor, nameof(Encrypt));
    }

    public Task<RecipeDecryptResponseDto> Decrypt(RecipeDecryptRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<RecipeDecryptResponseDto>(
            () =>
            {
                string cipherHex = EncryptionRules.EnsureCipherTextNotEmpty(dto.CipherHex);
                byte[] envelope = HexHelper.FromHex(cipherHex);

                // Parola mı gizli anahtar mı gerektiğini zarftaki tarif söyler.
                var selection = RecipeEngine.ReadSelection(envelope);
                string credential = selection.KeySource.Family == "password"
                    ? EncryptionRules.EnsurePasswordProvided(dto.Password)
                    : KeyPairRules.EnsurePrivateKeyProvided(dto.PrivateKey);

                var stopwatch = Stopwatch.StartNew();
                var result = RecipeEngine.Decrypt(envelope, credential, dto.SenderPublicKey);   // mühür ya da imza tutmazsa fırlatır
                double ms = stopwatch.Elapsed.TotalMilliseconds;

                return Task.FromResult(new RecipeDecryptResponseDto(
                    Encoding.UTF8.GetString(result.Plaintext),
                    RecipeEngine.Summarize(result.Selection),
                    result.Layout,
                    envelope.Length,
                    Math.Round(ms, 1),
                    ToDto(result.Signature)));

            }, logger, httpContextAccessor, nameof(Decrypt));
    }

    /// <summary>
    /// Bütün tarifleri (4 × 3 × 4 = 48) aynı metinle bir kez şifreleyip çözer.
    /// Anahtarlar ölçüm için bir kez üretilir, sonra atılır.
    /// </summary>
    public Task<RecipeCompareResponseDto> Compare(RecipeCompareRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<RecipeCompareResponseDto>(
            () =>
            {
                int textBytes = RecipeRules.EnsureCompareTextBytes(dto.TextBytes);
                var total = Stopwatch.StartNew();

                const string password = "olcum-parolasi-2026";
                byte[] text = RandomText(textBytes);

                var rsa = RsaHybridCipher.GenerateKeyPair(RsaHybridCipher.DefaultKeyBits);
                var mlkem = MlKemHybridCipher.IsSupported ? new MlKemHybridCipher().GenerateKeyPair() : null;
                var signingKeys = RecipeSigners.All
                    .Where(s => s.Available)
                    .ToDictionary(s => s.Id, s => s.Generate());

                var rows = new List<RecipeCompareRowDto>();
                foreach (var source in RecipeKeySources.All)
                foreach (var cipher in RecipeCiphers.All)
                foreach (var signature in Enum.GetValues<RecipeSignature>())
                {
                    var selection = new RecipeEngine.Selection(source, cipher, signature);
                    var summary = RecipeEngine.Summarize(selection);

                    if (!RecipeEngine.IsAvailable(selection))
                    {
                        rows.Add(new RecipeCompareRowDto(summary, false, 0, 0, 0, 0));
                        continue;
                    }

                    var (encryptWith, decryptWith) = source.Id switch
                    {
                        RecipeKeySource.MlKem768 => (mlkem!.PublicKey, mlkem.PrivateKey),
                        RecipeKeySource.Rsa3072 => (rsa.PublicKey, rsa.PrivateKey),
                        _ => (password, password),
                    };
                    string? signingKey = selection.Signer is { } s ? signingKeys[s.Id].PrivateKeyPem : null;

                    var sw = Stopwatch.StartNew();
                    var encrypted = RecipeEngine.Encrypt(selection, encryptWith, signingKey, text);
                    double encryptMs = sw.Elapsed.TotalMilliseconds;

                    sw.Restart();
                    var decrypted = RecipeEngine.Decrypt(encrypted.Envelope, decryptWith, null);
                    double decryptMs = sw.Elapsed.TotalMilliseconds;

                    if (!decrypted.Plaintext.AsSpan().SequenceEqual(text))
                        throw new EncryptionException(ErrorCodes.InternalServerError, $"Round trip failed for {summary.Name}.", 500);

                    rows.Add(new RecipeCompareRowDto(summary, true, encrypted.Envelope.Length,
                        encrypted.Envelope.Length - textBytes, Math.Round(encryptMs, 2), Math.Round(decryptMs, 2)));
                }

                return Task.FromResult(new RecipeCompareResponseDto(textBytes, rows, Math.Round(total.Elapsed.TotalMilliseconds)));

            }, logger, httpContextAccessor, nameof(Compare));
    }

    private static RecipeEngine.Selection Select(RecipeSelectionDto? recipe)
    {
        if (recipe is null)
            throw new EncryptionException(ErrorCodes.BadRequest, "A recipe is required.", 400);

        return new RecipeEngine.Selection(
            RecipeKeySources.Get(RecipeRules.EnsureKeySource(recipe.KeySource)),
            RecipeCiphers.Get(RecipeRules.EnsureCipher(recipe.Cipher)),
            RecipeRules.EnsureSignature(recipe.Signature));
    }

    private static RecipeSignatureDto? ToDto(RecipeEngine.SignatureCheck? check) =>
        check is null ? null : new RecipeSignatureDto(check.Algorithm, check.SenderFingerprint, check.SenderMatched);

    private static byte[] RandomText(int length)
    {
        const string letters = "abcdefghijklmnopqrstuvwxyz ";
        var bytes = new byte[length];
        for (int i = 0; i < length; i++) bytes[i] = (byte)letters[RandomNumberGenerator.GetInt32(letters.Length)];
        return bytes;
    }
}
