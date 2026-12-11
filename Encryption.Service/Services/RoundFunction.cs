using System.Numerics;

namespace Encryption.Service.Services;

public static class RoundFunction
{
    public static uint Apply(uint half, uint roundKey)
    {
        uint x = half ^ roundKey;

        x = SBox.SubstituteWord(x);

        x ^= BitOperations.RotateLeft(x, 5) ^ BitOperations.RotateLeft(x, 17);

        return x;
    }
}
