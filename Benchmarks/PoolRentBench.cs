using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Основной замер: аренда с возвратом против обычного new, по размерам.
///
/// Размеры подобраны так, чтобы пройти всю интересную область: мелкие буферы,
/// размеры около порога больших объектов и выше него, а также размер буфера
/// по умолчанию у Stream.CopyTo.
///
/// Отвечает на вопрос, с какого размера аренда быстрее обычного выделения
/// и где медленнее.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net80)]
[SimpleJob(RuntimeMoniker.Net90)]
[SimpleJob(RuntimeMoniker.Net10_0, baseline: true)]
public class PoolRentBench
{
    [Params(64, 1_024, 4_096, 16_384, 81_920, 84_999, 85_000, 1_048_576)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNew(Size);

    [Benchmark]
    public int Shared() => Subjects.RentShared(Size);

    [Benchmark]
    public int Created() => Subjects.RentCreated(Size);
}
