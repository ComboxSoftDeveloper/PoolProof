using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// С какого размера аренда становится быстрее обычного выделения.
///
/// В основном замере шаг слишком крупный: на 64 байтах быстрее new, на 1 024 -
/// уже пул, а что между ними, неизвестно. Здесь размеры идут вплотную, чтобы
/// граница получилась числом, а не диапазоном.
///
/// Третья строка - выделение без обнуления: на мелких размерах обнуление
/// занимает заметную часть времени new.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolThresholdBench
{
    [Params(32, 64, 96, 128, 192, 256, 384, 512, 768, 1_024, 2_048)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNew(Size);

    [Benchmark]
    public int Uninitialized() => Subjects.AllocateUninitialized(Size);

    [Benchmark]
    public int Shared() => Subjects.RentShared(Size);
}
