```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.20348.5386)
Intel Xeon Silver 4314 CPU 2.40GHz, 2 CPU, 64 logical and 32 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method      | Size  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------ |------ |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| **SameThread**  | **1024**  |   **844.9 ns** | **14.27 ns** | **13.35 ns** |  **1.00** |    **0.02** |      **64 B** |        **1.00** |
| CrossThread | 1024  | 1,520.6 ns | 29.85 ns | 49.04 ns |  1.80 |    0.06 |     152 B |        2.38 |
|             |       |            |          |          |       |         |           |             |
| **SameThread**  | **81920** |   **867.8 ns** | **16.94 ns** | **19.51 ns** |  **1.00** |    **0.03** |      **64 B** |        **1.00** |
| CrossThread | 81920 | 1,605.3 ns | 31.43 ns | 34.93 ns |  1.85 |    0.06 |     152 B |        2.38 |
