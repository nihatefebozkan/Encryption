using System.Security.Cryptography;
using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Service.Services.Recipes;

/// <summary>
/// ② Şifre + mühür yuvası. Ana sırdan (32 bayt) kendi anahtarlarını HKDF ile türetir,
/// metni şifreler ve mühürler.
///
///   Seal → [ nonce | şifreli metin | mühür ]
///   Open → önce mühür; tutmazsa tek bayt bile çözülmez.
///
/// <c>aad</c>: şifrelenmeyen ama mühre katılan baytlar (başlık + tarif + anahtar malzemesi).
/// <c>info</c>: HKDF etiketi; tarifin baytlarını içerir, yani farklı tarifler aynı sırdan
/// bile farklı anahtar türetir.
/// </summary>
public interface IRecipeCipher
{
    RecipeCipher Id { get; }
    string Name { get; }
    bool QuantumSafe { get; }
    bool Available { get; }
    string? Warning { get; }
    int NonceBytes { get; }
    int TagBytes { get; }

    byte[] Seal(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> plaintext);
    byte[] Open(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> sealedPart);
}

public static class RecipeCiphers
{
    public static readonly IReadOnlyList<IRecipeCipher> All =
    [
        new AesGcmSlot(),
        new ChaChaSlot(),
        new FeistelHmacSlot(),
    ];

    public static IRecipeCipher Get(RecipeCipher id) =>
        All.FirstOrDefault(c => c.Id == id)
        ?? throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown cipher: {id}.", 400);

    internal static byte[] Derive(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, string purpose, int length) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret.ToArray(), length, salt: [], info: [.. info, .. System.Text.Encoding.ASCII.GetBytes(purpose)]);

    internal static EncryptionException SealFailed() =>
        new(ErrorCodes.AuthenticationFailed, "Seal verification failed: wrong password/key or the ciphertext was modified.", 400);

    // ── AES-256-GCM ve ChaCha20-Poly1305: ikisi de AEAD, aynı kalıp ──

    private abstract class AeadSlot : IRecipeCipher
    {
        public abstract RecipeCipher Id { get; }
        public abstract string Name { get; }
        public bool QuantumSafe => true;   // 256 bit anahtar: Grover sonrası 128 bit eşdeğeri
        public abstract bool Available { get; }
        public string? Warning => null;
        public int NonceBytes => 12;
        public int TagBytes => 16;

        public byte[] Seal(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> plaintext)
        {
            byte[] key = Derive(secret, info, " aead", 32);
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceBytes);
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagBytes];
            try
            {
                Encrypt(key, nonce, plaintext, ciphertext, tag, aad);
                return [.. nonce, .. ciphertext, .. tag];
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        public byte[] Open(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> sealedPart)
        {
            if (sealedPart.Length < NonceBytes + TagBytes) throw RecipeKeySources.TooShort();

            byte[] key = Derive(secret, info, " aead", 32);
            var nonce = sealedPart[..NonceBytes];
            var ciphertext = sealedPart[NonceBytes..^TagBytes];
            var tag = sealedPart[^TagBytes..];
            byte[] plaintext = new byte[ciphertext.Length];
            try
            {
                Decrypt(key, nonce, ciphertext, tag, plaintext, aad);
                return plaintext;
            }
            catch (AuthenticationTagMismatchException)
            {
                throw SealFailed();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        protected abstract void Encrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext, Span<byte> tag, ReadOnlySpan<byte> aad);
        protected abstract void Decrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> tag, Span<byte> plaintext, ReadOnlySpan<byte> aad);
    }

    private sealed class AesGcmSlot : AeadSlot
    {
        public override RecipeCipher Id => RecipeCipher.AesGcm;
        public override string Name => "AES-256-GCM";
        public override bool Available => AesGcm.IsSupported;

        protected override void Encrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext, Span<byte> tag, ReadOnlySpan<byte> aad)
        {
            using var aes = new AesGcm(key, TagBytes);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);
        }

        protected override void Decrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> tag, Span<byte> plaintext, ReadOnlySpan<byte> aad)
        {
            using var aes = new AesGcm(key, TagBytes);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, aad);
        }
    }

    private sealed class ChaChaSlot : AeadSlot
    {
        public override RecipeCipher Id => RecipeCipher.ChaCha20Poly1305;
        public override string Name => "ChaCha20-Poly1305";
        public override bool Available => ChaCha20Poly1305.IsSupported;

        protected override void Encrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext, Span<byte> tag, ReadOnlySpan<byte> aad)
        {
            EnsureSupported();
            using var chacha = new ChaCha20Poly1305(key);
            chacha.Encrypt(nonce, plaintext, ciphertext, tag, aad);
        }

        protected override void Decrypt(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> tag, Span<byte> plaintext, ReadOnlySpan<byte> aad)
        {
            EnsureSupported();
            using var chacha = new ChaCha20Poly1305(key);
            chacha.Decrypt(nonce, ciphertext, tag, plaintext, aad);
        }

        private static void EnsureSupported()
        {
            if (!ChaCha20Poly1305.IsSupported)
                throw new EncryptionException(ErrorCodes.AlgorithmUnavailable, "This operating system does not support ChaCha20-Poly1305.", 400);
        }
    }

    // ── Kendi Feistel şifremiz (CTR) + HMAC-SHA256: Encrypt-then-MAC ──

    private sealed class FeistelHmacSlot : IRecipeCipher
    {
        private const int MacKeyBytes = 32;

        public RecipeCipher Id => RecipeCipher.MyFeistelHmac;
        public string Name => "Feistel (CTR) + HMAC-SHA256";
        // 128 bit anahtar: Grover sonrası 64 bit eşdeğeri. Üstelik tasarım kimse tarafından incelenmedi.
        public bool QuantumSafe => false;
        public bool Available => true;
        public string? Warning => "feistelEducational";
        public int NonceBytes => CtrMode.NonceSizeBytes;   // 4
        public int TagBytes => 32;

        public byte[] Seal(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> plaintext)
        {
            byte[] encKey = Derive(secret, info, " enc", KeySchedule.KeySizeBytes);
            byte[] macKey = Derive(secret, info, " mac", MacKeyBytes);
            try
            {
                // 4 baytlık nonce tek başına zayıf, ama tarifte her mesajın anahtarı tazedir
                // (yeni tuz ya da yeni kapsül), bu yüzden aynı anahtarla nonce tekrarı olmaz.
                byte[] body = CtrMode.Encrypt(new FeistelCipher(encKey), plaintext);   // [nonce 4 | şifreli]
                byte[] macInput = [.. aad, .. body];
                byte[] tag = HMACSHA256.HashData(macKey, macInput);
                return [.. body, .. tag];
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encKey);
                CryptographicOperations.ZeroMemory(macKey);
            }
        }

        public byte[] Open(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> info, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> sealedPart)
        {
            if (sealedPart.Length < NonceBytes + TagBytes) throw RecipeKeySources.TooShort();

            var body = sealedPart[..^TagBytes];
            var tag = sealedPart[^TagBytes..];
            byte[] encKey = Derive(secret, info, " enc", KeySchedule.KeySizeBytes);
            byte[] macKey = Derive(secret, info, " mac", MacKeyBytes);
            try
            {
                byte[] macInput = [.. aad, .. body];
                byte[] expected = HMACSHA256.HashData(macKey, macInput);
                if (!CryptographicOperations.FixedTimeEquals(expected, tag))
                    throw SealFailed();

                return CtrMode.Decrypt(new FeistelCipher(encKey), body);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encKey);
                CryptographicOperations.ZeroMemory(macKey);
            }
        }
    }
}
