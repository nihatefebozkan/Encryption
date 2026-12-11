namespace Encryption.Domain.Interfaces;

public interface IBlockCipher
{
    int BlockSizeBytes { get; }

    ulong EncryptBlock(ulong block);

    ulong DecryptBlock(ulong block);
}
