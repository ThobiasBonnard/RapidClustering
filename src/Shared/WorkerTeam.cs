using System.Runtime.ExceptionServices;

namespace RapidClustering;

internal sealed class WorkerTeam : IDisposable
{
    private const int EveryProcessor = -1;
    private const int SmallestNumberOfItemsPerWorker = 64;
    private const int LargestSize = 256;

    private readonly Barrier _startAndEnd;
    private readonly Thread[] _helpers;
    private Action<int>? _work;
    private ExceptionDispatchInfo? _firstFailure;

    public WorkerTeam(int size)
    {
        Size = size;
        _startAndEnd = new Barrier(size);
        _helpers = new Thread[size - 1];
        for (var helper = 0; helper < _helpers.Length; helper++)
        {
            var worker = helper + 1;
            _helpers[helper] = new Thread(() => HelpUntilDisposed(worker)) { IsBackground = true };
            _helpers[helper].Start();
        }
    }

    public int Size { get; }

    public static int LargestSizeFor(int itemCount) =>
        Math.Clamp(itemCount / SmallestNumberOfItemsPerWorker, 1, LargestSize);

    public static int ChooseSize(int maxDegreeOfParallelism, int itemCount)
    {
        if (maxDegreeOfParallelism is < EveryProcessor or 0)
        {
            throw new ArgumentOutOfRangeException(
                "MaxDegreeOfParallelism",
                maxDegreeOfParallelism,
                $"The maximum degree of parallelism must be at least 1, or {EveryProcessor} to use every processor.");
        }

        var allowed = maxDegreeOfParallelism == EveryProcessor ? Environment.ProcessorCount : maxDegreeOfParallelism;
        return Math.Min(allowed, LargestSizeFor(itemCount));
    }

    public void Run(Action<int> work)
    {
        _work = work;
        _startAndEnd.SignalAndWait();
        Attempt(work, worker: 0);
        _startAndEnd.SignalAndWait();
        _firstFailure?.Throw();
    }

    public void ForEachBlock(int itemCount, int blockSize, Action<int, int, int> work)
    {
        var nextStart = 0L;
        Run(worker =>
        {
            while (Volatile.Read(ref _firstFailure) is null)
            {
                var start = Interlocked.Add(ref nextStart, blockSize) - blockSize;
                if (start >= itemCount)
                {
                    return;
                }

                work(worker, (int)start, (int)Math.Min(start + blockSize, itemCount));
            }
        });
    }

    public void Dispose()
    {
        _work = null;
        _startAndEnd.SignalAndWait();
        foreach (var helper in _helpers)
        {
            helper.Join();
        }

        _startAndEnd.Dispose();
    }

    private void HelpUntilDisposed(int worker)
    {
        while (true)
        {
            _startAndEnd.SignalAndWait();
            if (_work is not { } work)
            {
                return;
            }

            Attempt(work, worker);
            _startAndEnd.SignalAndWait();
        }
    }

    private void Attempt(Action<int> work, int worker)
    {
        try
        {
            work(worker);
        }
        catch (Exception exception)
        {
            Interlocked.CompareExchange(ref _firstFailure, ExceptionDispatchInfo.Capture(exception), null);
        }
    }
}
