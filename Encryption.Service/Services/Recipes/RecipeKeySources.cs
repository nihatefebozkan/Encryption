// ML-KEM anahtarlarının PEM biçimi .NET'te hâlâ "deneysel" (SYSLIB5006). Bilerek kapatıyoruz.
#pragma warning disable SYSLIB5006

using System.Buffers.Binary;
using System.Security.Cryptography;
using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Service.Services.Recipes;

/// <summary>
/// ① Anahtar yuvası. Görevi: her mesaj için 32 baytlık taze bir "ana sır" üretmek
/// ve alıcının aynı sırra ulaşabilmesi için zarfa ne yazılması gerektiğini söylemek.
///
///   gönderen: Create(kimlik) → (zarfa yazılacak "anahtar malzemesi", ana sır)
///   alıcı   : Recover(kimlik, anahtar malzemesi) → aynı ana sır
///
/// Parolada malzeme = tuz; ML-KEM'de kapsül; RSA'da kilitli sır.
/// </summary>
public interface IRecipeKeySource
{
    RecipeKeySource Id { get; }
    string Name { get; }
    /// <summary>"password" | "keypair"</summary>
    string Family { get; }
    bool QuantumSafe { get; }
    bool Available { get; }
    /// <summary>Zayıf halka uyarısı; yoksa null.</summary>
    string? Warning { get; }

    /// <summary>Önizleme için malzemenin boyu.</summary>
    int MaterialBytes { get; }
    /// <summary>Zarfta bu yuvanın parçasının adı: "salt" | "capsule" | "wrapped".</summary>
    string PartKey { get; }

    (byte[] Material, byte[] Secret) Create(string credential);
    /// <summary>Zarfın bu noktasından malzemeyi okur; kaç bayt tuttuğunu döndürür.</summary>
    int ReadMaterialLength(ReadOnlySpan<byte> rest);
    byte[] Recover(string credential, ReadOnlySpan<byte> material);
}

public static class RecipeKeySources
{
    public const int SecretBytes = 32;

    public static readonly IReadOnlyList<IRecipeKeySource> All =
    [
        new Argon2idSource(),
        new Pbkdf2Source(),
        new MlKemSource(),
        new RsaSource(),
    ];

    public static IRecipeKeySource Get(RecipeKeySource id) =>
        All.FirstOrDefault(s => s.Id == id)
        ?? throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown key source: {id}.", 400);

    // ── Parola tabanlılar: malzeme = 16 baytlık rastgele tuz ────────

    private abstract class PasswordSource : IRecipeKeySource
    {
        public abstract RecipeKeySource Id { get; }
        public abstract string Name { get; }
        public string Family => "password";
        public bool QuantumSafe => true;
        public bool Available => true;
        public abstract string? Warning { get; }
        public int MaterialBytes => PasswordKey.SaltSizeBytes;
        public string PartKey => "salt";

        public (byte[] Material, byte[] Secret) Create(string credential)
        {
            byte[] salt = PasswordKey.NewSalt();
            return (salt, Derive(credential, salt));
        }

        public int ReadMaterialLength(ReadOnlySpan<byte> rest) =>
            rest.Length >= MaterialBytes ? MaterialBytes : throw TooShort();

        public byte[] Recover(string credential, ReadOnlySpan<byte> material) => Derive(credential, material);

        protected abstract byte[] Derive(string password, ReadOnlySpan<byte> salt);

        protected static void EnsurePassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new EncryptionException(ErrorCodes.PasswordRequired, "A password is required for this recipe.", 400);
        }
    }

    private sealed class Argon2idSource : PasswordSource
    {
        public override RecipeKeySource Id => RecipeKeySource.Argon2id;
        public override string Name => "Argon2id";
        public override string? Warning => null;

        protected override byte[] Derive(string password, ReadOnlySpan<byte> salt)
        {
            EnsurePassword(password);
            return PasswordKey.DeriveBytes(password, salt, SecretBytes);   // 19 MiB, 2 tekrar
        }
    }

    private sealed class Pbkdf2Source : PasswordSource
    {
        /// <summary>OWASP'ın PBKDF2-HMAC-SHA256 için önerdiği tekrar sayısı.</summary>
        public const int Iterations = 600_000;

        public override RecipeKeySource Id => RecipeKeySource.Pbkdf2;
        public override string Name => "PBKDF2-SHA256";
        // Bellek istemez: ekran kartıyla paralel parola denemesi Argon2id'e göre çok daha ucuz.
        public override string? Warning => "pbkdf2NoMemory";

        protected override byte[] Derive(string password, ReadOnlySpan<byte> salt)
        {
            EnsurePassword(password);
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, SecretBytes);
        }
    }

    // ── ML-KEM-768: malzeme = 1088 baytlık kapsül ───────────────────

    private sealed class MlKemSource : IRecipeKeySource
    {
        public RecipeKeySource Id => RecipeKeySource.MlKem768;
        public string Name => "ML-KEM-768";
        public string Family => "keypair";
        public bool QuantumSafe => true;
        public bool Available => MLKem.IsSupported;
        public string? Warning => null;
        public int MaterialBytes => MlKemHybridCipher.CapsuleSizeBytes;
        public string PartKey => "capsule";

        public (byte[] Material, byte[] Secret) Create(string credential)
        {
            EnsureSupported();
            using var kem = MlKemHybridCipher.ImportPublic(credential);
            kem.Encapsulate(out byte[] capsule, out byte[] secret);
            return (capsule, secret);
        }

        public int ReadMaterialLength(ReadOnlySpan<byte> rest) =>
            rest.Length >= MaterialBytes ? MaterialBytes : throw TooShort();

        // Yanlış anahtar ya da bozuk kapsül hata VERMEZ; başka bir sır çıkar ve
        // şifre yuvasının mührü tutmaz. Kullanıcı "mühür doğrulanamadı" görür.
        public byte[] Recover(string credential, ReadOnlySpan<byte> material)
        {
            EnsureSupported();
            using var kem = MlKemHybridCipher.ImportPrivate(credential);
            return kem.Decapsulate(material.ToArray());
        }

        private static void EnsureSupported()
        {
            if (!MLKem.IsSupported)
                throw new EncryptionException(ErrorCodes.AlgorithmUnavailable,
                    "This operating system does not support ML-KEM.", 400);
        }
    }

    // ── RSA-3072: malzeme = [uzunluk 2 | OAEP ile kilitlenmiş 32 baytlık sır] ──

    private sealed class RsaSource : IRecipeKeySource
    {
        private const int LengthFieldBytes = 2;

        public RecipeKeySource Id => RecipeKeySource.Rsa3072;
        public string Name => "RSA-3072 (OAEP)";
        public string Family => "keypair";
        public bool QuantumSafe => false;
        public bool Available => true;
        public string? Warning => "rsaQuantum";
        public int MaterialBytes => LengthFieldBytes + RsaHybridCipher.DefaultKeyBits / 8;   // 3072 bit için 386
        public string PartKey => "wrapped";

        public (byte[] Material, byte[] Secret) Create(string credential)
        {
            using var rsa = RsaHybridCipher.ImportPublic(credential);
            byte[] secret = RandomNumberGenerator.GetBytes(SecretBytes);
            byte[] wrapped = rsa.Encrypt(secret, RSAEncryptionPadding.OaepSHA256);

            byte[] material = new byte[LengthFieldBytes + wrapped.Length];
            BinaryPrimitives.WriteUInt16BigEndian(material, (ushort)wrapped.Length);
            wrapped.CopyTo(material, LengthFieldBytes);
            return (material, secret);
        }

        public int ReadMaterialLength(ReadOnlySpan<byte> rest)
        {
            if (rest.Length < LengthFieldBytes) throw TooShort();
            int length = LengthFieldBytes + BinaryPrimitives.ReadUInt16BigEndian(rest);
            return rest.Length >= length ? length : throw TooShort();
        }

        public byte[] Recover(string credential, ReadOnlySpan<byte> material)
        {
            using var rsa = RsaHybridCipher.ImportPrivate(credential);
            byte[] secret;
            try
            {
                secret = rsa.Decrypt(material[LengthFieldBytes..].ToArray(), RSAEncryptionPadding.OaepSHA256);
            }
            catch (CryptographicException)
            {
                throw new EncryptionException(ErrorCodes.KeyUnwrapFailed,
                    "The wrapped key could not be opened: the private key does not belong to this envelope or the data was modified.", 400);
            }

            if (secret.Length != SecretBytes)
                throw new EncryptionException(ErrorCodes.AuthenticationFailed, "The unwrapped secret has an unexpected length: the data was modified.", 400);
            return secret;
        }
    }

    internal static EncryptionException TooShort() =>
        new(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short or corrupted; make sure the whole value was copied.", 400);
}
