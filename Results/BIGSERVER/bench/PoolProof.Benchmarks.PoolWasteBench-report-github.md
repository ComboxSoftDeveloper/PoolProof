```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.20348.5386)
Intel Xeon Silver 4314 CPU 2.40GHz, 2 CPU, 64 logical and 32 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method | Profile    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------- |----------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| **New**    | **PowerOfTwo** |   **961.15 ns** | **19.242 ns** | **43.038 ns** |  **1.00** |    **0.06** |   **21784 B** |        **1.00** |
| Shared | PowerOfTwo |    14.90 ns |  0.177 ns |  0.166 ns |  0.02 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **JustOver**   | **1,081.68 ns** | **22.376 ns** | **65.624 ns** |  **1.00** |    **0.08** |   **21792 B** |        **1.00** |
| Shared | JustOver   |    15.10 ns |  0.056 ns |  0.052 ns |  0.01 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **Network**    |   **334.73 ns** |  **9.478 ns** | **27.647 ns** |  **1.01** |    **0.12** |    **5064 B** |        **1.00** |
| Shared | Network    |    15.09 ns |  0.158 ns |  0.148 ns |  0.05 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **StreamCopy** | **3,565.97 ns** | **35.989 ns** | **33.664 ns** | **1.000** |    **0.01** |   **81944 B** |        **1.00** |
| Shared | StreamCopy |    14.65 ns |  0.127 ns |  0.113 ns | 0.004 |    0.00 |         - |        0.00 |
