using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Аренда и возврат в одном потоке против возврата в другом.
///
/// У общего пула первый уровень хранения - слот, локальный для потока. Массив,
/// возвращённый в другом потоке, в этот слот не попадает, и следующая аренда
/// в исходном потоке может не найти ничего.
///
/// Переход между потоками входит в обе строки: в контрольной он тоже есть,
/// но возврат делается на месте.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolThreadBench
{
    [Params(1_024, 81_920)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int SameThread() => Subjects.RentSharedSameThread(Size);

    [Benchmark]
    public int CrossThread() => Subjects.RentSharedCrossThread(Size);
}
