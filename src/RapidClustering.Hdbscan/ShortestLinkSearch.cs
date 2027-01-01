using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

internal sealed class ShortestLinkSearch<TDistances>
    where TDistances : struct, IIndexedDistances
{
    private const int Unknown = -1;
    private const int SeveralGroups = -1;
    private const long NoLink = long.MaxValue;

    private readonly TDistances _distances;
    private readonly float[] _coreDistances;
    private readonly WorkerTeam _team;
    private readonly int[] _groups;
    private readonly int[] _closestOutside;
    private readonly float[] _shortestPossibleLengths;
    private readonly long[] _shortestLinks;
    private readonly int[] _groupsOfBlocks;
    private readonly float[] _smallestCoreDistances;
    private readonly BlocksByDistance[] _blocksByWorker;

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
        _groupsOfBlocks = new int[ItemBlocks.CountFor(coreDistances.Length)];
        _smallestCoreDistances = [.. coreDistances.Chunk(ItemBlocks.Size).Select(block => block.Min())];
        _blocksByWorker = new BlocksByDistance[team.Size];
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

        for (var block = 0; block < _groupsOfBlocks.Length; block++)
        {
            var (start, end) = ItemBlocks.RangeOf(block, _groups.Length);
            var hasOneGroup = !_groups.AsSpan(start, end - start).ContainsAnyExcept(_groups[start]);
            _groupsOfBlocks[block] = hasOneGroup ? _groups[start] : SeveralGroups;
        }

        _team.ForEachBlock(_groups.Length, ItemBlocks.Size, (worker, start, end) =>
        {
            var blocks = _blocksByWorker[worker] ??= new BlocksByDistance(_groups.Length);
            FindClosestOutside(start, end, blocks);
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

    private void FindClosestOutside(int start, int end, BlocksByDistance blocks)
    {
        Span<LinkSearch> searches = stackalloc LinkSearch[ItemBlocks.Size];
        var count = 0;
        for (var item = start; item < end; item++)
        {
            if (_closestOutside[item] == Unknown && _shortestPossibleLengths[item] < ShortestLengthOf(_groups[item]))
            {
                searches[count++] = new LinkSearch(item);
            }
        }

        if (count == 0)
        {
            return;
        }

        blocks.SortFrom(_distances, start / ItemBlocks.Size);
        for (var position = 0; position < blocks.Count && count > 0; position++)
        {
            var (block, smallestPossible) = blocks[position];
            for (var index = count - 1; index >= 0; index--)
            {
                ref var search = ref searches[index];
                search.Limit = Math.Min(search.Limit, ShortestLengthOf(_groups[search.Item]));
                if (search.Limit <= Math.Max(smallestPossible, _shortestPossibleLengths[search.Item]))
                {
                    Finish(search);
                    search = searches[--count];
                }
                else if (MayHaveShorterLink(search, block))
                {
                    SearchBlock(ref search, block);
                }
            }
        }

        foreach (var search in searches[..count])
        {
            Finish(search);
        }
    }

    private float ShortestLengthOf(int group) => LengthOf(Volatile.Read(ref _shortestLinks[group]));

    private bool MayHaveShorterLink(LinkSearch search, int block) =>
        _groupsOfBlocks[block] != _groups[search.Item]
        && _smallestCoreDistances[block] < search.Limit
        && _distances.SmallestPossibleToBlock(search.Item, block) < search.Limit;

    private void Finish(LinkSearch search)
    {
        ref var shortestPossible = ref _shortestPossibleLengths[search.Item];
        if (search.Closest != Unknown && search.Length <= search.Limit)
        {
            _closestOutside[search.Item] = search.Closest;
            shortestPossible = search.Length;
            return;
        }

        shortestPossible = Math.Max(shortestPossible, search.Limit);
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

    private void SearchBlock(ref LinkSearch search, int block)
    {
        ref var firstCoreDistance = ref MemoryMarshal.GetArrayDataReference(_coreDistances);
        ref var firstGroup = ref MemoryMarshal.GetArrayDataReference(_groups);
        var group = _groups[search.Item];
        var lengthBefore = search.Length;
        var (position, end) = ItemBlocks.RangeOf(block, _groups.Length);
        for (; position <= end - Vector256<float>.Count; position += Vector256<float>.Count)
        {
            var isDenseEnough = Vector256.LessThan(
                Vector256.LoadUnsafe(ref firstCoreDistance, (nuint)position),
                Vector256.Create(search.Limit)).AsInt32();
            var isInside = Vector256.Equals(
                Vector256.LoadUnsafe(ref firstGroup, (nuint)position),
                Vector256.Create(group));
            var candidates = Vector256.AndNot(isDenseEnough, isInside).ExtractMostSignificantBits();
            for (; candidates != 0; candidates &= candidates - 1)
            {
                KeepIfCloser(ref search, position + BitOperations.TrailingZeroCount(candidates));
            }
        }

        for (; position < end; position++)
        {
            if (_groups[position] != group)
            {
                KeepIfCloser(ref search, position);
            }
        }

        if (search.Length < lengthBefore)
        {
            ReplaceIfShorter(ref _shortestLinks[group], Pack(search.Length, search.Item));
        }
    }

    private void KeepIfCloser(ref LinkSearch search, int other)
    {
        var coreDistance = Math.Max(_coreDistances[search.Item], _coreDistances[other]);
        var length = Math.Max(coreDistance, _distances.Between(search.Item, other));
        if (length < search.Limit)
        {
            search.Closest = other;
            search.Length = length;
            search.Limit = length;
        }
    }

    private struct LinkSearch(int item)
    {
        public readonly int Item = item;
        public int Closest = Unknown;
        public float Length = float.PositiveInfinity;
        public float Limit = float.PositiveInfinity;
    }
}
