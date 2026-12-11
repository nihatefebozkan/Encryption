namespace Encryption.Domain.Enums
{
    public enum CipherAlgorithm : byte
    {
        MyFeistel = 1,
        AesGcm = 2,
        ChaCha20Poly1305 = 3,
        Caesar = 4,
        Vigenere = 5,
        RsaOaepAesGcm = 6,
        MlKemAesGcm = 7,
        // 8 boş bırakıldı (ML-KEM + ML-DSA ayrı yöntem olarak planlanmıştı; artık bir tarif).
        Recipe = 9,      // Kendi Şifreni Kur: yuvalar zarfın içinde yazılı
    }
}
