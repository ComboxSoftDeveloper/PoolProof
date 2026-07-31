```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.17763.3165/1809/October2018Update/Redstone5)
AMD Ryzen 9 5950X 3.39GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 10.0.5 (10.0.5, 10.0.526.15411), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.5 (10.0.5, 10.0.526.15411), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method      | Size  | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------ |------ |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| **SameThread**  | **1024**  | **1.058 μs** | **0.0073 μs** | **0.0068 μs** |  **1.00** |    **0.01** |      **64 B** |        **1.00** |
| CrossThread | 1024  | 1.121 μs | 0.0225 μs | 0.0655 μs |  1.06 |    0.06 |     152 B |        2.38 |
|             |       |          |           |           |       |         |           |             |
| **SameThread**  | **81920** | **1.079 μs** | **0.0040 μs** | **0.0038 μs** |  **1.00** |    **0.00** |      **64 B** |        **1.00** |
| CrossThread | 81920 | 1.056 μs | 0.0209 μs | 0.0392 μs |  0.98 |    0.04 |     154 B |        2.41 |
