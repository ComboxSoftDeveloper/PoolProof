using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Возврат с очисткой против возврата без неё.
///
/// Return по умолчанию массив не чистит, и следующий арендатор получает данные
/// предыдущего. Замер показывает, сколько очистка занимает на разных размерах.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net80)]
[SimpleJob(RuntimeMoniker.Net90)]
[SimpleJob(RuntimeMoniker.Net10_0, baseline: true)]
public class PoolClearBench
{
    [Params(1_024, 16_384, 81_920, 1_048_576)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int Shared() => Subjects.RentShared(Size);

    [Benchmark]
    public int SharedClear() => Subjects.RentSharedClear(Size);
}
