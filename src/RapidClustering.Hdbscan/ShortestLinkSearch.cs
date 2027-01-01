using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

internal sealed class ShortestLinkSearch<TDistances>
    where TDistances : struct, IIndexedDistances
{
    private const int ItemsPerBlock = 16;
    private const int Unknown = -1;
    private const long NoLink = long.MaxValue;

    private readonly TDistances _distances;
    private readonly float[] _coreDistances;
    private readonly WorkerTeam _team;
    private readonly int[] _groups;
    private readonly int[] _closestOutside;
    private readonly float[] _shortestPossibleLengths;
    private readonly long[] _shortestLinks;

    public ShortestLinkSearch(TDistances distances, float[] coreDistances, WorkerTeam team)
    {
        _distances = distances;
        _coreDistances = coreDistances;
        _team = team;
        _groups = new int[coreDistances.Length];
        _closestOutside = new int[coreDistances.Length];
        _shortestPossibleLengths = [.. coreDistances];
        _shortestLinks = new long[coreDistances.Length];
        Array.Fill(_closestOutside, Unknown);
    }

    public void Run(DisjointGroups groups)
    {
        Array.Fill(_shortestLinks, NoLink);
        for (var item = 0; item < _groups.Length; item++)
        {
            _groups[item] = groups.Find(item);
        }

        for (var item = 0; item < _groups.Length; item++)
        {
            KeepClosestIfStillOutside(item);
        }

        _team.ForEachBlock(_groups.Length, ItemsPerBlock, (_, start, end) =>
        {
            for (var item = start; item < end; item++)
            {
                if (_closestOutside[item] == Unknown)
                {
                    FindClosestOutside(item);
                }
            }
        });
    }

    public bool TryGetShortestLink(int group, out (int First, int Second, float Length) link)
    {
        var shortest = _shortestLinks[group];
        if (shortest == NoLink)
        {
            link = default;
            return false;
        }

        var item = (int)shortest;
        link = (item, _closestOutside[item], LengthOf(shortest));
        return true;
    }

    private static long Pack(float length, int item) =>
        ((long)BitConverter.SingleToInt32Bits(length) << 32) | (uint)item;

    private static float LengthOf(long link) =>
        link == NoLink ? float.PositiveInfinity : BitConverter.Int32BitsToSingle((int)(link >> 32));

    private void KeepClosestIfStillOutside(int item)
    {
        var closest = _closestOutside[item];
        if (closest == Unknown)
        {
            return;
        }

        if (_groups[closest] == _groups[item])
        {
            _closestOutside[item] = Unknown;
            return;
        }

        ref var shortest = ref _shortestLinks[_groups[item]];
        shortest = Math.Min(shortest, Pack(_shortestPossibleLengths[item], item));
    }

    private void FindClosestOutside(int item)
    {
        ref var shortestOfGroup = ref _shortestLinks[_groups[item]];
        var limit = LengthOf(Volatile.Read(ref shortestOfGroup));
        if (_shortestPossibleLengths[item] >= limit)
        {
            return;
        }

        var (closest, length) = FindCloserThan(limit, item);
        _shortestPossibleLengths[item] = length;
        if (closest == Unknown)
        {
            return;
        }

        _closestOutside[item] = closest;
        ReplaceIfShorter(ref shortestOfGroup, Pack(length, item));
    }

    private static void ReplaceIfShorter(ref long shortest, long link)
    {
        var current = Volatile.Read(ref shortest);
        while (link < current)
        {
            var found = Interlocked.CompareExchange(ref shortest, link, current);
            if (found == current)
            {
                return;
            }

            current = found;
        }
    }

    private (int Closest, float Length) FindCloserThan(float limit, int item)
    {
        ref var firstCoreDistance = ref MemoryMarshal.GetArrayDataReference(_coreDistances);
        ref var firstGroup = ref MemoryMarshal.GetArrayDataReference(_groups);
        var width = Vector256<float>.Count;
        var group = Vector256.Create(_groups[item]);
        var shortestPossible = _shortestPossibleLengths[item];
        var closest = Unknown;
        var position = 0;
        for (; position <= _groups.Length - width && limit > shortestPossible; position += width)
        {
            var isDenseEnough = Vector256.LessThan(
                Vector256.LoadUnsafe(ref firstCoreDistance, (nuint)position),
                Vector256.Create(limit)).AsInt32();
            var isInside = Vector256.Equals(Vector256.LoadUnsafe(ref firstGroup, (nuint)position), group);
            var candidates = Vector256.AndNot(isDenseEnough, isInside).ExtractMostSignificantBits();
            for (; candidates != 0; candidates &= candidates - 1)
            {
                KeepIfCloser(item, position + BitOperations.TrailingZeroCount(candidates), ref closest, ref limit);
            }
        }

        for (; position < _groups.Length && limit > shortestPossible; position++)
        {
            if (_groups[position] != _groups[item])
            {
                KeepIfCloser(item, position, ref closest, ref limit);
            }
        }

        return (closest, limit);
    }

    private void KeepIfCloser(int item, int other, ref int closest, ref float limit)
    {
        var coreDistance = Math.Max(_coreDistances[item], _coreDistances[other]);
        var length = Math.Max(coreDistance, _distances.Between(item, other));
        if (length < limit)
        {
            closest = other;
            limit = length;
        }
    }
}
