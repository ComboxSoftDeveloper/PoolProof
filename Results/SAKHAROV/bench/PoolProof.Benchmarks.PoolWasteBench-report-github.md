```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.20348.5139)
Intel Xeon W-2255 CPU 3.70GHz, 1 CPU, 20 logical and 10 physical cores
.NET SDK 11.0.100-preview.6.26359.118
  [Host]    : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.1 (10.0.1, 10.0.125.57005), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  

```
| Method | Profile    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------- |----------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| **New**    | **PowerOfTwo** | **1,099.29 ns** | **19.290 ns** | **21.440 ns** |  **1.00** |    **0.03** |   **21784 B** |        **1.00** |
| Shared | PowerOfTwo |    14.74 ns |  0.249 ns |  0.233 ns |  0.01 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **JustOver**   | **1,100.65 ns** | **20.218 ns** | **34.332 ns** |  **1.00** |    **0.04** |   **21792 B** |        **1.00** |
| Shared | JustOver   |    14.23 ns |  0.163 ns |  0.136 ns |  0.01 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **Network**    |   **256.23 ns** |  **5.125 ns** | **14.202 ns** |  **1.00** |    **0.08** |    **5064 B** |        **1.00** |
| Shared | Network    |    15.84 ns |  0.343 ns |  0.408 ns |  0.06 |    0.00 |         - |        0.00 |
|        |            |             |           |           |       |         |           |             |
| **New**    | **StreamCopy** | **3,410.49 ns** | **67.178 ns** | **96.344 ns** | **1.001** |    **0.04** |   **81944 B** |        **1.00** |
| Shared | StreamCopy |    13.59 ns |  0.190 ns |  0.168 ns | 0.004 |    0.00 |         - |        0.00 |
