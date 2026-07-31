using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// То же сравнение, что в PoolUninitializedBench, но массив после получения
/// заполняется целиком.
///
/// В соседнем замере ни один из трёх способов в массив не пишет, а new при этом
/// обнуляет память и тем самым обращается ко всем её страницам. Выделение без
/// обнуления к страницам не обращается и переносит эту работу на первую запись.
/// Значит часть отличия в PoolUninitializedBench - это не сэкономленное время,
/// а отложенная работа.
///
/// Здесь запись уравнивает все три способа, и остаётся только разница
/// в получении памяти.
///
/// Строка Existing - нижняя граница: массив создан и уже заполнен, остаётся
/// только запись. Она нужна ещё и потому, что пул отдаёт один и тот же массив,
/// а new каждый раз просит у системы новую память. Без нижней границы это
/// отличие пула не отделить от остального.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net80)]
[SimpleJob(RuntimeMoniker.Net90)]
[SimpleJob(RuntimeMoniker.Net10_0, baseline: true)]
public class PoolTouchBench
{
    /// <summary>
    /// Массив на самый большой размер из набора. Создаётся один раз до замеров
    /// и переиспользуется: его страницы тронуты, память получена.
    /// </summary>
    private byte[] _existing = null!;

    [Params(4_096, 16_384, 81_920, 1_048_576)]
    public int Size { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _existing = new byte[1_048_576];
        Array.Fill(_existing, (byte)1);
    }

    /// <summary>
    /// Нижняя граница: массив уже есть, остаётся только запись. Всё, что выше
    /// этой строки у остальных способов, занято получением памяти.
    /// </summary>
    [Benchmark]
    public int Existing() => Subjects.FillExisting(_existing, Size);

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNewFilled(Size);

    [Benchmark]
    public int Uninitialized() => Subjects.AllocateUninitializedFilled(Size);

    [Benchmark]
    public int Shared() => Subjects.RentSharedFilled(Size);
}
