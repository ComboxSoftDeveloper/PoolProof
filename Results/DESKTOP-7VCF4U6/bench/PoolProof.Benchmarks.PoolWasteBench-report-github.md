```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.19045.6466/22H2/2022Update)
Intel Core i9-10900KF CPU 3.70GHz, 1 CPU, 20 logical and 10 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method | Profile    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------- |----------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| **New**    | **PowerOfTwo** |   **529.71 ns** | **10.397 ns** | **10.212 ns** |  **1.00** |    **0.03** |   **21784 B** |        **1.00** |
| Shared | PowerOfTwo |    10.63 ns |  0.054 ns |  0.051 ns |  0.02 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **JustOver**   |   **538.05 ns** |  **8.274 ns** |  **7.739 ns** |  **1.00** |    **0.02** |   **21792 B** |        **1.00** |
| Shared | JustOver   |    10.93 ns |  0.098 ns |  0.092 ns |  0.02 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **Network**    |   **152.51 ns** |  **1.126 ns** |  **0.998 ns** |  **1.00** |    **0.01** |    **5064 B** |        **1.00** |
| Shared | Network    |    10.62 ns |  0.037 ns |  0.031 ns |  0.07 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **StreamCopy** | **1,804.52 ns** |  **6.120 ns** |  **5.724 ns** | **1.000** |    **0.00** |   **81944 B** |        **1.00** |
| Shared | StreamCopy |    10.67 ns |  0.049 ns |  0.046 ns | 0.006 |    0.00 |         - |        0.00 |
