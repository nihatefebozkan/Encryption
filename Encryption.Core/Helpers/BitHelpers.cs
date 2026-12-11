namespace Encryption.Core.Helpers;

public static class BitHelpers
{
    public static (uint left, uint right) SplitBlock(ulong block)
    {
        uint left = (uint)(block >> 32);
        uint right = (uint)(block);
        return (left, right);
    }
    public static ulong JoinBlock(uint left, uint right)
    {
        return ((ulong)left << 32) | right;
    }
    public static string ToBinary(ulong value)
    {
        return Convert.ToString((long)value, 2).PadLeft(64, '0');
    }
    public static int DiffBits(ulong a, ulong b)
    {
        return System.Numerics.BitOperations.PopCount(a ^ b);
    }
}
