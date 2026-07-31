using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using PoolProof.Enums;

namespace PoolProof.Benchmarks;

/// <summary>
/// Тот же замер на размерах из четырёх профилей: степень двойки, на единицу
/// больше степени двойки, размер сетевого буфера и размер буфера Stream.CopyTo.
///
/// Профиль JustOver - худший случай для пула: запрос на единицу больше степени
/// двойки попадает в следующий бакет. Потерю памяти на этом считает отчёт
/// extra, здесь замеряется время.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolWasteBench
{
    private int[] _sizes = null!;
    private int _next;

    [Params(SizeProfile.PowerOfTwo, SizeProfile.JustOver, SizeProfile.Network, SizeProfile.StreamCopy)]
    public SizeProfile Profile { get; set; }

    [GlobalSetup]
    public void Setup() => _sizes = Profile switch
    {
        SizeProfile.PowerOfTwo => [1_024, 4_096, 16_384, 65_536],
        SizeProfile.JustOver => [1_025, 4_097, 16_385, 65_537],
        SizeProfile.Network => [1_460, 1_500, 8_192, 9_000],
        _ => [Subjects.StreamCopyBuffer, Subjects.StreamCopyBuffer, Subjects.StreamCopyBuffer, Subjects.StreamCopyBuffer],
    };

    private int Next() => _sizes[_next = (_next + 1) % _sizes.Length];

    [Benchmark(Baseline = true)]
    public int New() => Subjects.AllocateNew(Next());

    [Benchmark]
    public int Shared() => Subjects.RentShared(Next());
}
