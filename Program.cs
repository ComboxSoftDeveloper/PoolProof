using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Running;
using PoolProof.Benchmarks;
using PoolProof.Diagnostics;
using System.Text;

// Отчёты уезжают в репозиторий, а консоль на разных машинах пишет
// по-разному: где-то CP866, где-то UTF-8. Кодировка задаётся здесь,
// чтобы файлы везде получались одинаковыми.
Console.OutputEncoding = new UTF8Encoding(false);

if (args.Contains("reports"))
{
    Diagnostic.Run();
    return;
}

if (args.Contains("extra"))
{
    Extra.Run();
    return;
}

if (args.Contains("loh"))
{
    // Количество буферов идёт следующим аргументом. Каждый замер снимается
    // своим процессом: иначе 32 буфера возьмутся из тех, что вернул в пул
    // предыдущий замер, и колонка выделенных байт получится вдвое меньше.
    int index = Array.IndexOf(args, "loh");
    int[] counts = index + 1 < args.Length && int.TryParse(args[index + 1], out int one)
        ? [one]
        : [16, 32, 64];

    LohGrowth.RunGrowth(counts);
    return;
}

if (args.Contains("seq"))
{
    LohGrowth.RunSequential();
    return;
}

if (args.Contains("copy"))
{
    // Вид потока идёт следующим аргументом: memory, sub, buffer, file, async.
    int index = Array.IndexOf(args, "copy");
    string kind = index + 1 < args.Length ? args[index + 1] : "sub";

    LohGrowth.RunCopy(kind);
    return;
}

ManualConfig config = ManualConfig.Create(DefaultConfig.Instance)
    .AddExporter(MarkdownExporter.GitHub)
    .AddExporter(HtmlExporter.Default)
    .AddExporter(CsvExporter.Default);

Type[] benchmarks =
[
    typeof(PoolRentBench),
    typeof(PoolWasteBench),
    typeof(PoolClearBench),
    typeof(PoolThreadBench),
    typeof(PoolCapacityBench),
    typeof(PoolThresholdBench),
    typeof(PoolUninitializedBench),
    typeof(PoolTouchBench),
    typeof(PoolParallelBench),
];

BenchmarkSwitcher switcher = BenchmarkSwitcher.FromTypes(benchmarks);

if (args.Length > 0)
{
    switcher.Run(args, config);
    return;
}

switcher.RunAll(config);

// Все замеры:  dotnet run -c Release -f net10.0
// Один класс:  dotnet run -c Release -f net10.0 -- --filter *PoolRentBench*
// Отчёты:      dotnet run -c Release -f net10.0 -- reports
// Проверки:    dotnet run -c Release -f net10.0 -- extra
// Прирост LOH: dotnet run -c Release -f net10.0 -- loh 64
// По очереди:  dotnet run -c Release -f net10.0 -- seq
// CopyTo:      dotnet run -c Release -f net10.0 -- copy sub
