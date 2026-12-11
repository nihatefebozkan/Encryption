namespace Encryption.Service.Services;

public static class SBox
{
    public static readonly byte[] Table = Generate(2026);

    public static uint SubstituteWord(uint x)
    {
        byte b0 = Table[x & 0xFF];
        byte b1 = Table[(x >> 8) & 0xFF];
        byte b2 = Table[(x >> 16) & 0xFF];
        byte b3 = Table[x >> 24];

        return (uint)(b0 | (b1 << 8) | (b2 << 16) | (b3 << 24));
    }

    private static byte[] Generate(int seed)
    {
        var table = new byte[256];
        for (int i = 0; i < 256; i++)
            table[i] = (byte)i;

        var rng = new Random(seed);
        for (int i = 255; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (table[i], table[j]) = (table[j], table[i]);
        }
        return table;
    }
}
