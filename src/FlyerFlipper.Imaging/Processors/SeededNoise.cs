using FlyerFlipper.Core.Pipeline;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// Repeatable randomness for the noise processors: a value depends only on the seed, the image's file name
/// and the position asked about, never on the order or thread it is asked from.
/// </summary>
/// <remarks>
/// Preview and export render an image separately, so noise that differed between runs would save something
/// other than what was on screen. The file name is mixed in so that a folder's images don't all carry the
/// identical pattern. <c>HashCode</c> and <c>string.GetHashCode</c> are no use here: both are randomized per
/// process.
/// </remarks>
internal readonly struct SeededNoise
{
    private readonly ulong _key;

    private SeededNoise(ulong key) => _key = key;

    public static SeededNoise For(int seed, ProcessedImage image)
    {
        // FNV-1a over the name's UTF-16 units.
        var hash = 14695981039346656037UL;
        if (image.Metadata.TryGetValue(ImageMetadataKeys.SourceFileName, out var name))
        {
            foreach (var c in name)
            {
                hash = (hash ^ c) * 1099511628211UL;
            }
        }

        return new SeededNoise(Mix(hash ^ Mix((uint)seed)));
    }

    /// <summary>64 random bits for a position.</summary>
    public ulong Bits(int x, int y) => Mix(_key ^ Mix(((ulong)(uint)y << 32) | (uint)x));

    /// <summary>Turns 16 random bits (the low ones of <paramref name="bits"/>) into a value from -1 to 1.</summary>
    public static double ToSigned(ulong bits) => ((bits & 0xFFFF) / 32767.5) - 1.0;

    /// <summary>The SplitMix64 step: spreads every input bit over the whole result.</summary>
    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
