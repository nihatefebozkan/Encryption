using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Encryption.Core.Exceptions;
using Encryption.Domain.Dtos;
using Encryption.Domain.Enums;
using Encryption.Domain.Models;

namespace Encryption.Service.Services.Recipes;

/// <summary>
/// Tarif motoru: seçilen yuvaları tek bir zarfta birleştirir.
///
///   zarf = [ 01 | 09 | anahtar | şifre | imza | anahtar malzemesi | nonce | şifreli( iç ) | mühür ]
///          └ başlık ┘└──────── tarif ────────┘└─ ① yuvanın çıktısı ┘└──── ② yuvanın çıktısı ────┘
///
///   iç (imzasız) = metin
///   iç (imzalı)  = [ uzunluk 2 | gönderenin açık anahtarı | uzunluk 2 | imza | metin ]
///
///   ① anahtar yuvası : kimlik (parola / açık anahtar) → 32 baytlık taze ana sır + zarfa yazılacak malzeme
///   ② şifre yuvası   : ana sır ──HKDF(tarif)──► anahtar(lar) → şifrele + mühürle
///   ③ imza yuvası    : gönderen, "bağlam | başlık | tarif | malzeme | metin"i imzalar
///
/// Mühür, şifrelenmeyen her şeyi de kapsar (başlık + tarif + malzeme): tarifi değiştirmek
/// ya da malzemeye dokunmak çözmeyi reddettirir. HKDF etiketi tarifin baytlarını içerdiği
/// için aynı sır farklı tariflerde farklı anahtar verir.
///
/// İmza neden şifrenin İÇİNDE? Dışarıda olsaydı zarfı ele geçiren herkes mesajın kimden
/// geldiğini görürdü. İmza neden malzemeyi de kapsıyor? Alıcı mesajı açıp başka birine
/// yeniden şifreleyemesin: yeni zarfın kapsülü/tuzu farklı olacağı için imza tutmaz.
/// </summary>
public static class RecipeEngine
{
    public const int RecipeBytes = 3;
    public const int PrefixBytes = CipherEnvelope.HeaderSize + RecipeBytes;   // 5
    private const int LengthFieldBytes = 2;

    private static readonly byte[] InfoPrefix = Encoding.ASCII.GetBytes("Encryption recipe v1 ");
    private static readonly byte[] SignContext = Encoding.ASCII.GetBytes("Encryption recipe v1 signature");

    public sealed record Selection(IRecipeKeySource KeySource, IRecipeCipher Cipher, RecipeSignature Signature)
    {
        public IRecipeSigner? Signer => RecipeSigners.Get(Signature);
        public byte[] Bytes => [(byte)KeySource.Id, (byte)Cipher.Id, (byte)Signature];
        public byte[] Prefix => [.. CipherEnvelope.Header(CipherAlgorithm.Recipe), .. Bytes];
        public byte[] Info => [.. InfoPrefix, .. Bytes];
    }

    public sealed record SignatureCheck(string Algorithm, string SenderFingerprint, bool? SenderMatched);

    public sealed record Result(
        byte[] Envelope,
        byte[] Plaintext,
        Selection Selection,
        IReadOnlyList<RecipePartDto> Layout,
        SignatureCheck? Signature);

    // ── Şifrele ──────────────────────────────────────────────────────

    public static Result Encrypt(Selection selection, string credential, string? signingKey, ReadOnlySpan<byte> plaintext)
    {
        EnsureAvailable(selection);

        var (material, secret) = selection.KeySource.Create(credential);
        try
        {
            byte[] aad = [.. selection.Prefix, .. material];
            byte[] message = plaintext.ToArray();

            byte[] inner = message;
            SignatureCheck? check = null;
            if (selection.Signer is { } signer)
            {
                var (signature, rawPublic) = signer.Sign(signingKey!, SignedData(aad, message));
                inner = [.. Field(rawPublic), .. Field(signature), .. message];
                check = new SignatureCheck(signer.Name, RecipeSigners.Fingerprint(rawPublic), null);
            }

            byte[] sealedPart = selection.Cipher.Seal(secret, selection.Info, aad, inner);
            byte[] envelope = [.. aad, .. sealedPart];

            return new Result(envelope, message, selection, Layout(selection, material, sealedPart, message.Length), check);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }

    // ── Çöz ──────────────────────────────────────────────────────────

    /// <summary>Zarfın içindeki tarifi okur (kimlik gerekmez).</summary>
    public static Selection ReadSelection(ReadOnlySpan<byte> envelope)
    {
        if (CipherEnvelope.Peek(envelope) != CipherAlgorithm.Recipe)
            throw new EncryptionException(ErrorCodes.AlgorithmMismatch, "This envelope was not produced by a recipe.", 400);
        if (envelope.Length < PrefixBytes)
            throw RecipeKeySources.TooShort();

        var keySource = (RecipeKeySource)envelope[2];
        var cipher = (RecipeCipher)envelope[3];
        var signature = (RecipeSignature)envelope[4];

        if (!Enum.IsDefined(keySource) || !Enum.IsDefined(cipher) || !Enum.IsDefined(signature))
            throw new EncryptionException(ErrorCodes.UnknownAlgorithmId, "The recipe inside the envelope is not recognised.", 400);

        return new Selection(RecipeKeySources.Get(keySource), RecipeCiphers.Get(cipher), signature);
    }

    /// <param name="expectedSender">Alıcının beklediği gönderenin açık anahtarı (PEM); verilmezse yalnızca imza kontrol edilir.</param>
    public static Result Decrypt(ReadOnlySpan<byte> envelope, string credential, string? expectedSender)
    {
        var selection = ReadSelection(envelope);
        EnsureAvailable(selection);

        var rest = envelope[PrefixBytes..];
        int materialLength = selection.KeySource.ReadMaterialLength(rest);
        byte[] material = rest[..materialLength].ToArray();
        var sealedPart = rest[materialLength..];
        byte[] aad = envelope[..(PrefixBytes + materialLength)].ToArray();

        byte[] secret = selection.KeySource.Recover(credential, material);
        byte[] inner;
        try
        {
            inner = selection.Cipher.Open(secret, selection.Info, aad, sealedPart);   // önce mühür
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }

        if (selection.Signer is not { } signer)
            return new Result(envelope.ToArray(), inner, selection,
                Layout(selection, material, sealedPart.ToArray(), inner.Length), null);

        // Mühür tuttu; şimdi imza. Biçim bozuksa da imza geçersiz sayılır.
        if (!TryReadField(inner, 0, out byte[] rawPublic, out int next)
            || !TryReadField(inner, next, out byte[] signature, out int textStart))
            throw SignatureInvalid();

        byte[] message = inner[textStart..];
        if (!signer.Verify(rawPublic, SignedData(aad, message), signature))
            throw SignatureInvalid();

        bool? matched = null;
        if (!string.IsNullOrWhiteSpace(expectedSender))
        {
            matched = CryptographicOperations.FixedTimeEquals(signer.RawFromPublicPem(expectedSender), rawPublic);
            if (matched == false)
                throw new EncryptionException(ErrorCodes.SenderMismatch,
                    $"The signature is valid, but it was made with a different key ({RecipeSigners.Fingerprint(rawPublic)}), not the sender you expected.", 400);
        }

        return new Result(envelope.ToArray(), message, selection,
            Layout(selection, material, sealedPart.ToArray(), message.Length),
            new SignatureCheck(signer.Name, RecipeSigners.Fingerprint(rawPublic), matched));
    }

    // ── Önizleme ve özet ─────────────────────────────────────────────

    /// <summary>Şifrelemeden zarf düzeni: her parçanın boyu (içerik boş).</summary>
    public static IReadOnlyList<RecipePartDto> Preview(Selection selection, int textBytes)
    {
        var parts = new List<RecipePartDto>
        {
            new("header", "hdr", CipherEnvelope.HeaderSize, ""),
            new("recipe", "hdr", RecipeBytes, ""),
            new(selection.KeySource.PartKey, PartKind(selection.KeySource), selection.KeySource.MaterialBytes, ""),
            new("nonce", "nonce", selection.Cipher.NonceBytes, ""),
        };
        if (selection.Signer is { } signer)
        {
            parts.Add(new("senderKey", "sig", LengthFieldBytes + signer.PublicKeyBytes, ""));
            parts.Add(new("signature", "sig", LengthFieldBytes + signer.SignatureBytes, ""));
        }
        parts.Add(new("body", "body", textBytes, ""));
        parts.Add(new("tag", "tag", selection.Cipher.TagBytes, ""));
        return parts;
    }

    public static RecipeSummaryDto Summarize(Selection selection)
    {
        var warnings = new List<string>();
        if (selection.KeySource.Warning is { } k) warnings.Add(k);
        if (selection.Cipher.Warning is { } c) warnings.Add(c);
        if (selection.Signer is null) warnings.Add("noSender");

        string name = $"{selection.KeySource.Name} + {selection.Cipher.Name}"
                      + (selection.Signer is { } s ? $" + {s.Name}" : "");

        return new RecipeSummaryDto(
            new RecipeSelectionDto((byte)selection.KeySource.Id, (byte)selection.Cipher.Id, (byte)selection.Signature),
            Convert.ToHexString(selection.Bytes),
            name,
            selection.KeySource.Family,
            QuantumSafe: selection.KeySource.QuantumSafe && selection.Cipher.QuantumSafe,   // imzaların hepsi kuantum sonrası
            AuthenticatesSender: selection.Signer is not null,
            warnings);
    }

    public static bool IsAvailable(Selection selection) =>
        selection.KeySource.Available && selection.Cipher.Available && (selection.Signer?.Available ?? true);

    // ── Yardımcılar ──────────────────────────────────────────────────

    private static byte[] SignedData(byte[] aad, byte[] message) => [.. SignContext, .. aad, .. message];

    private static byte[] Field(byte[] value)
    {
        byte[] field = new byte[LengthFieldBytes + value.Length];
        BinaryPrimitives.WriteUInt16BigEndian(field, (ushort)value.Length);
        value.CopyTo(field, LengthFieldBytes);
        return field;
    }

    private static bool TryReadField(byte[] data, int offset, out byte[] value, out int next)
    {
        value = [];
        next = offset;
        if (data.Length - offset < LengthFieldBytes) return false;
        int length = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset));
        if (data.Length - offset - LengthFieldBytes < length) return false;
        value = data[(offset + LengthFieldBytes)..(offset + LengthFieldBytes + length)];
        next = offset + LengthFieldBytes + length;
        return true;
    }

    private static EncryptionException SignatureInvalid() =>
        new(ErrorCodes.SignatureInvalid, "The seal held, but the signature is invalid: the message was not signed by this key or the contents were altered.", 400);

    private static IReadOnlyList<RecipePartDto> Layout(Selection selection, byte[] material, byte[] sealedPart, int textBytes)
    {
        int nonce = selection.Cipher.NonceBytes;
        int tag = selection.Cipher.TagBytes;
        byte[] encrypted = sealedPart[nonce..^tag];

        // Akış şifrelerinde (GCM, ChaCha, CTR) şifreli bayt i, düz bayt i'nin karşılığıdır;
        // bu yüzden şifreli kısım da imza / metin diye bölünerek gösterilebilir.
        var parts = new List<RecipePartDto>
        {
            Part("header", "hdr", CipherEnvelope.Header(CipherAlgorithm.Recipe)),
            Part("recipe", "hdr", selection.Bytes),
            Part(selection.KeySource.PartKey, PartKind(selection.KeySource), material),
            Part("nonce", "nonce", sealedPart[..nonce]),
        };
        int signedPrefix = encrypted.Length - textBytes;
        if (selection.Signer is { } signer && signedPrefix > 0)
        {
            int keyField = LengthFieldBytes + signer.PublicKeyBytes;
            parts.Add(Part("senderKey", "sig", encrypted[..keyField]));
            parts.Add(Part("signature", "sig", encrypted[keyField..signedPrefix]));
        }
        parts.Add(Part("body", "body", encrypted[signedPrefix..]));
        parts.Add(Part("tag", "tag", sealedPart[^tag..]));
        return parts;
    }

    private static string PartKind(IRecipeKeySource source) => source.Family == "password" ? "salt" : "wrap";

    private static RecipePartDto Part(string key, string kind, byte[] bytes) =>
        new(key, kind, bytes.Length, Convert.ToHexString(bytes));

    private static void EnsureAvailable(Selection selection)
    {
        if (!IsAvailable(selection))
            throw new EncryptionException(ErrorCodes.AlgorithmUnavailable,
                "This operating system does not support one of the recipe's parts.", 400);
    }
}
