using CodeSimilarity.Core.Normalization;

namespace CodeSimilarity.Core.Fingerprinting;

internal readonly record struct FingerprintKey(ulong Hash, int Length);

internal readonly record struct Fingerprint(FingerprintKey Key, int Position, TokenSegment Segment);

internal static class Winnowing
{
    internal const int GramSize = 5;
    private const int WindowSize = 4;
    private const ulong RollingBase = 1_000_003;

    public static List<Fingerprint> Create(NormalizedCode code)
    {
        var tokenHashes = new ulong[code.Tokens.Length];
        for (var index = 0; index < tokenHashes.Length; index++)
        {
            tokenHashes[index] = HashToken(code.Tokens[index].Value);
        }

        var fingerprints = new List<Fingerprint>();
        foreach (var segment in code.Segments)
        {
            var gramSize = Math.Min(GramSize, segment.End - segment.Start);
            var hashes = HashGrams(tokenHashes.AsSpan(segment.Start, segment.End - segment.Start), gramSize);
            var windowSize = Math.Min(WindowSize, hashes.Length);
            var minima = new int[hashes.Length];
            var front = 0;
            var back = 0;
            var lastSelected = -1;
            for (var index = 0; index < hashes.Length; index++)
            {
                if (front < back && minima[front] <= index - windowSize)
                {
                    front++;
                }

                // Removing equal values chooses the rightmost minimum in each window.
                while (front < back && hashes[minima[back - 1]] >= hashes[index])
                {
                    back--;
                }

                minima[back++] = index;
                var selected = minima[front];
                if (index + 1 >= windowSize && selected != lastSelected)
                {
                    fingerprints.Add(new Fingerprint(new FingerprintKey(hashes[selected], gramSize), segment.Start + selected, segment));
                    lastSelected = selected;
                }
            }
        }

        return fingerprints;
    }

    private static ulong[] HashGrams(ReadOnlySpan<ulong> tokens, int gramSize)
    {
        var hashes = new ulong[tokens.Length - gramSize + 1];
        var leadingWeight = 1UL;
        var hash = 0UL;
        unchecked
        {
            for (var index = 0; index < gramSize; index++)
            {
                hash = hash * RollingBase + tokens[index];
                if (index > 0)
                {
                    leadingWeight *= RollingBase;
                }
            }

            hashes[0] = hash;
            for (var index = 1; index < hashes.Length; index++)
            {
                hashes[index] = (hashes[index - 1] - tokens[index - 1] * leadingWeight) * RollingBase + tokens[index + gramSize - 1];
            }
        }

        return hashes;
    }

    private static ulong HashToken(string value)
    {
        const ulong offsetBasis = 14_695_981_039_346_656_037;
        const ulong prime = 1_099_511_628_211;
        var hash = offsetBasis;
        unchecked
        {
            foreach (var character in value)
            {
                hash = (hash ^ (byte)character) * prime;
                hash = (hash ^ (byte)(character >> 8)) * prime;
            }
        }

        return hash;
    }
}
