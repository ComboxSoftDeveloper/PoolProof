using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace PoolProof.Benchmarks;

/// <summary>
/// Сколько массивов одного размера можно держать арендованными, пока пул
/// ещё способен их переиспользовать.
///
/// Общий пул хранит ограниченное число массивов каждого размера, поэтому
/// с ростом Count аренда начинает выделять память. Колонка Allocated
/// показывает, где проходит эта граница.
/// </summary>
[MemoryDiagnoser(false)]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class PoolCapacityBench
{
    private byte[][] _buffer = null!;

    [Params(1, 8, 64, 512, 1_024)]
    public int Count { get; set; }

    /// <summary>
    /// Два размера: мелкий буфер и размер буфера Stream.CopyTo. Первый попадает
    /// в обычную кучу, второй - в кучу больших объектов, и вместимость пула
    /// для них может отличаться.
    /// </summary>
    [Params(1_024, 81_920)]
    public int Size { get; set; }

    [GlobalSetup]
    public void Setup() => _buffer = new byte[Count][];

    [Benchmark]
    public int RentMany() => Subjects.RentSharedMany(Size, _buffer);
}
