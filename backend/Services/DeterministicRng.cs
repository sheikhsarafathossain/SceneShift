using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SceneShift.Api.Services;

public static class DeterministicRng
{
    public const ulong DomainCore = 0x9E3779B97F4A7C15UL;
    public const ulong DomainLikes = 0xBF58476D1CE4E5B9UL;
    public const ulong DomainReviewCount = 0x94D049BB133111EBUL;
    public const ulong DomainReviewItemBase = 0xD6E8FEB86659FD93UL;
    public const ulong DomainTrailer = 0xA0761D6478BD642FUL;

    public static bool TryParseSeed(string? rawSeed, out ulong seed)
    {
        if (string.IsNullOrWhiteSpace(rawSeed))
        {
            seed = 0;
            return false;
        }

        var trimmed = rawSeed.Trim();
        if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return ulong.TryParse(trimmed[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out seed);
        }

        if (ulong.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
        {
            return true;
        }

        // Fallback: hash arbitrary non-numeric strings deterministically into 64-bit space.
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(trimmed));
        seed = BitConverter.ToUInt64(hashBytes, 0);
        return true;
    }

    public static ulong HashLocale(string localeCode)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(localeCode));
        return BitConverter.ToUInt64(hashBytes, 0);
    }

    /// <summary>
    /// Combines user seed, locale, and invariant catalog index using MAD-style mixing and SplitMix64 finalization.
    /// </summary>
    public static ulong DeriveSeed(ulong userSeed, ulong localeHash, int page, long sequenceIndex, ulong domainTag)
    {
        unchecked
        {
            var madPage = userSeed * 6364136223846793005UL + (ulong)page * 1442695040888963407UL;
            var state = madPage ^ localeHash ^ ((ulong)sequenceIndex * 0x9E3779B97F4A7C15UL) ^ domainTag;
            return SplitMix64(state);
        }
    }

    public static int SampleStaticCount(ulong seed)
    {
        var rng = new SeededSequence(seed);
        return rng.NextInt(0, 11); // Static integer 0..10
    }

    public static ulong SplitMix64(ulong x)
    {
        unchecked
        {
            x += 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }

    public static int ToBogusIntSeed(ulong seed) =>
        unchecked((int)(seed ^ (seed >> 32)));

    public static int SampleProbabilisticCount(double average, ulong seed)
    {
        var clamped = Math.Clamp(average, 0.0, 10.0);
        var floorCount = (int)Math.Floor(clamped);
        var fraction = clamped - floorCount;
        if (fraction <= 0.0)
        {
            return floorCount;
        }

        var rng = new SeededSequence(seed);
        var u = rng.NextDouble();
        return floorCount + (u < fraction ? 1 : 0);
    }
}

public sealed class SeededSequence
{
    private ulong _state;

    public SeededSequence(ulong seed)
    {
        _state = seed == 0 ? 0x243F6A8885A308D3UL : seed;
    }

    public ulong NextUInt64()
    {
        _state = DeterministicRng.SplitMix64(_state);
        return _state;
    }

    public double NextDouble() =>
        (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    public float NextFloat() => (float)NextDouble();

    public float NextRange(float min, float max) =>
        min + (max - min) * NextFloat();

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            return minInclusive;
        }

        var span = (ulong)(maxExclusive - minInclusive);
        return minInclusive + (int)(NextUInt64() % span);
    }

    public T Pick<T>(IReadOnlyList<T> items)
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("Cannot pick from an empty collection.");
        }

        return items[NextInt(0, items.Count)];
    }
}
