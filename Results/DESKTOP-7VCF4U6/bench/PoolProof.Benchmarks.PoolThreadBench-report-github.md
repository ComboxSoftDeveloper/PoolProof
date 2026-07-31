```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.19045.6466/22H2/2022Update)
Intel Core i9-10900KF CPU 3.70GHz, 1 CPU, 20 logical and 10 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method      | Size  | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------ |------ |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| **SameThread**  | **1024**  | **591.3 ns** |  **4.61 ns** |  **4.31 ns** |  **1.00** |    **0.01** |      **64 B** |        **1.00** |
| CrossThread | 1024  | 892.2 ns | 17.65 ns | 18.12 ns |  1.51 |    0.03 |     152 B |        2.38 |
|             |       |          |          |          |       |         |           |             |
| **SameThread**  | **81920** | **590.7 ns** |  **1.67 ns** |  **1.57 ns** |  **1.00** |    **0.00** |      **64 B** |        **1.00** |
| CrossThread | 81920 | 893.2 ns | 17.32 ns | 17.01 ns |  1.51 |    0.03 |     152 B |        2.38 |
