using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Аренда против выделения без обнуления на больших размерах.
///
/// Обычный new обнуляет массив, и на больших буферах это заметная часть его
/// времени. GC.AllocateUninitializedArray обнуление пропускает. Сравнение
/// с ним показывает, насколько пул быстрее на самом деле, а насколько
/// он быстрее только обнуления.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolUninitializedBench
{
    [Params(4_096, 16_384, 81_920, 1_048_576)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNew(Size);

    [Benchmark]
    public int Uninitialized() => Subjects.AllocateUninitialized(Size);

    [Benchmark]
    public int Shared() => Subjects.RentShared(Size);
}
