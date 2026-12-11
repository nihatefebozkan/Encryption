using System.Buffers.Binary;
using System.Numerics;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

public static class KeySchedule
{
    public const int KeySizeBytes = 16;
    public const int Rounds = 16;
    private const uint GoldenRatio = 0x9E3779B9;

    public static uint[] Expand(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeySizeBytes)
            throw new EncryptionException(ErrorCodes.InvalidKeySize, $"The key must be {KeySizeBytes} bytes.", 400);

        uint a = BinaryPrimitives.ReadUInt32BigEndian(key[0..4]);
        uint b = BinaryPrimitives.ReadUInt32BigEndian(key[4..8]);
        uint c = BinaryPrimitives.ReadUInt32BigEndian(key[8..12]);
        uint d = BinaryPrimitives.ReadUInt32BigEndian(key[12..16]);

        var roundKeys = new uint[Rounds];

        for (int i = 0; i < Rounds; i++)
        {
            uint t = a
                   ^ BitOperations.RotateLeft(b, 3)
                   ^ BitOperations.RotateLeft(c, 11)
                   ^ BitOperations.RotateLeft(d, 19)
                   ^ (GoldenRatio * (uint)(i + 1));

            t = SBox.SubstituteWord(t);

            roundKeys[i] = t;
            (a, b, c, d) = (b, c, d, t);
        }

        return roundKeys;
    }
}
