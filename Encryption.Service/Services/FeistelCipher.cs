using Encryption.Core.Helpers;
using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

public sealed class FeistelCipher : IBlockCipher
{
    private readonly uint[] _roundKeys;

    public FeistelCipher(ReadOnlySpan<byte> key)
    {
        _roundKeys = KeySchedule.Expand(key);
    }

    public int BlockSizeBytes => 8;

    public ulong EncryptBlock(ulong block) => Process(block, decrypt: false);

    public ulong DecryptBlock(ulong block) => Process(block, decrypt: true);

    private ulong Process(ulong block, bool decrypt)
    {
        var (left, right) = BitHelpers.SplitBlock(block);

        for (int i = 0; i < KeySchedule.Rounds; i++)
        {
            int k = decrypt ? KeySchedule.Rounds - 1 - i : i;
            uint f = RoundFunction.Apply(right, _roundKeys[k]);
            (left, right) = (right, left ^ f);
        }

        return BitHelpers.JoinBlock(right, left);
    }
}
