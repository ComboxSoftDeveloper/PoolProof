using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Аренда против выделения в нескольких потоках сразу.
///
/// Все остальные замеры однопоточные, и на них можно возразить, что под
/// нагрузкой результат другой: у пула есть блокировки, а у выделения - общая
/// куча. Замер повторяет аренду в нескольких потоках сразу.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolParallelBench
{
    private const int Iterations = 1_024;

    [Params(1, 4, 16)]
    public int Threads { get; set; }

    [Params(1_024, 81_920)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNewParallel(Size, Threads, Iterations);

    [Benchmark]
    public int Shared() => Subjects.RentSharedParallel(Size, Threads, Iterations);
}
