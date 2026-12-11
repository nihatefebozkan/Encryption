namespace Encryption.Domain.Enums;

// "Kendi Şifreni Kur" tarifinin üç yuvası. Numaralar zarfa yazılır:
//
//   [ 01 | 09 | anahtar | şifre | imza | … ]
//
// Bu yüzden bir numara yayımlandıktan sonra ASLA değişmez; yeni seçenek yeni numara alır.

/// <summary>① Anahtar nereden geliyor?</summary>
public enum RecipeKeySource : byte
{
    Argon2id = 1,    // parola → RFC 9106
    Pbkdf2 = 2,      // parola → NIST SP 800-132
    MlKem768 = 3,    // açık anahtar → FIPS 203 (kuantum sonrası)
    Rsa3072 = 4,     // açık anahtar → RSA-OAEP-SHA256 (kuantumda kırılır)
}

/// <summary>② Metni ne şifreliyor ve mühürlüyor?</summary>
public enum RecipeCipher : byte
{
    AesGcm = 1,            // AES-256-GCM
    ChaCha20Poly1305 = 2,  // ChaCha20-Poly1305
    MyFeistelHmac = 3,     // kendi Feistel şifremiz (CTR) + HMAC-SHA256 — eğitim amaçlı
}

/// <summary>③ Gönderen imzalıyor mu? (İmzalar 2. adımda gelecek.)</summary>
public enum RecipeSignature : byte
{
    None = 0,
    MlDsa65 = 1,       // FIPS 204
    SlhDsa128s = 2,    // FIPS 205, küçük imza
    SlhDsa128f = 3,    // FIPS 205, hızlı imzalama
}
