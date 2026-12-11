using System.Buffers.Binary;
using System.Security.Cryptography;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

// CTR (Counter): blok şifreyi bir AKIŞ şifresine çevirir.
//   sayaç bloğu  = [ nonce (32 bit) | sayaç (32 bit) ]
//   anahtar akışı = Encrypt(sayaç bloğu)
//   şifreli metin = düz metin ⊕ anahtar akışı
// Dolgu gerekmez, DecryptBlock hiç kullanılmaz, aynı mesaj her seferinde farklı nonce ile farklı çıkar.
// Bütünlük SAĞLAMAZ: şifreli metindeki bir bit çevrilirse düz metindeki aynı bit sessizce çevrilir.
public static class CtrMode
{
    public const int NonceSizeBytes = 4;

    // Çıktı biçimi: [ nonce (4 byte) | şifreli metin ]
    public static byte[] Encrypt(IBlockCipher cipher, ReadOnlySpan<byte> plain)
    {
        uint nonce = BinaryPrimitives.ReadUInt32BigEndian(RandomNumberGenerator.GetBytes(NonceSizeBytes));

        byte[] output = new byte[NonceSizeBytes + plain.Length];
        BinaryPrimitives.WriteUInt32BigEndian(output, nonce);
        plain.CopyTo(output.AsSpan(NonceSizeBytes));
        Transform(cipher, nonce, output.AsSpan(NonceSizeBytes));
        return output;
    }

    public static byte[] Decrypt(IBlockCipher cipher, ReadOnlySpan<byte> encrypted)
    {
        if (encrypted.Length < NonceSizeBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The data does not contain a nonce.", 400);

        uint nonce = BinaryPrimitives.ReadUInt32BigEndian(encrypted[..NonceSizeBytes]);
        byte[] data = encrypted[NonceSizeBytes..].ToArray();
        Transform(cipher, nonce, data);
        return data;
    }

    // Şifreleme ve çözme AYNI işlemdir: veri ⊕ anahtar akışı.
    public static void Transform(IBlockCipher cipher, uint nonce, Span<byte> data)
    {
        int bs = cipher.BlockSizeBytes;
        long blockCount = (data.Length + bs - 1) / bs;
        if (blockCount > (1L << 32))
            throw new EncryptionException(ErrorCodes.CounterOverflow, "Counter overflow: a single nonce covers at most 2^32 blocks (32 GB).", 400);

        Span<byte> keystream = stackalloc byte[8];
        for (long i = 0; i < blockCount; i++)
        {
            ulong counterBlock = ((ulong)nonce << 32) | (uint)i;
            BinaryPrimitives.WriteUInt64BigEndian(keystream, cipher.EncryptBlock(counterBlock));

            int offset = (int)(i * bs);
            int len = Math.Min(bs, data.Length - offset);
            for (int j = 0; j < len; j++)
                data[offset + j] ^= keystream[j];
        }
    }
}
