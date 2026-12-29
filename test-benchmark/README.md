# Type-provider benchmarks

`BenchmarkSuiteProject` references the working-tree project; `BenchmarkSuitePublished` references exactly NuGet System.Linq.Dynamic.Core 1.8.2 (the latest stable version checked on 2026-12-29). Both compile the same benchmark and entry-point source into separately named assemblies and processes. Keep the references and pinned version explicit when updating the comparison.

## Results: 2026-12-29

BenchmarkDotNet 0.15.8, .NET 10.0.16, SDK 11.0.101, Windows 11, AMD Ryzen 9 7940HX. Working-tree commit `6eca4ad` compared with NuGet 1.8.2. Unless noted otherwise, results use `MediumRun` (2 launches, 10 warmups and 15 measurement iterations per launch). The project and NuGet runs are separate processes; their loaded assemblies and reflection caches can differ. The tables report means, not paired measurements or confidence intervals. Small differences should not be treated as conclusive.

### Default provider and parsing

| Workload | Parameter | NuGet 1.8.2 | Project |
|---|---|---:|---:|
| Resolve full name | Marked | 2.924 ms | 11.21 µs |
| Resolve full name | Additional | 2.899 ms | 18.86 µs |
| Resolve full name | Missing | 3.442 ms | 17.74 µs |
| Resolve simple name | Marked | 2.902 ms | 3.002 ms |
| Resolve simple name | Additional | 2.898 ms | 3.005 ms |
| Resolve simple name | Missing | 3.005 ms | 2.962 ms |
| Cold GetCustomTypes | Fresh provider | 3.034 ms | 3.196 ms |
| Cold GetExtensionMethods | Fresh provider | 3.051 ms | 3.154 ms |
| Parse, warm config | `it + 1` | 58.67 µs | 58.02 µs |
| Parse, fresh config | `it + 1` | 3.954 ms | 396.65 µs |
| Parse, warm config | `Math.Abs(it)` | 27.83 µs | 28.61 µs |
| Parse, fresh config | `Math.Abs(it)` | 3.853 ms | 359.27 µs |
| Concurrent discovery | 1 worker | 3.591 ms | 3.088 ms |
| Concurrent discovery | 2 workers | 4.325 ms | 6.019 ms |

### Warm provider: short run

These four cases used `ShortRun` for both projects (1 launch, 3 warmups and 3 measured iterations) to complete the interrupted NuGet run within the time limit. They are especially noisy; the cached cases measure only a few nanoseconds and their reported error intervals exceed the means.

| Workload | Cache | NuGet 1.8.2 | Project |
|---|---|---:|---:|
| GetCustomTypes | Disabled | 2.991 ms | 4.345 ms |
| GetExtensionMethods | Disabled | 4.579 ms | 4.376 ms |
| GetCustomTypes | Enabled | 3.413 ns | 11.57 ns |
| GetExtensionMethods | Enabled | 2.165 ns | 10.69 ns |

### Abstract provider: fixed assembly set

| Workload | Assemblies | Name | NuGet 1.8.2 | Project |
|---|---:|---|---:|---:|
| FindMarkedTypes | 1 | Marked | 4.494 µs | 4.237 µs |
| FindMarkedTypes | 1 | Additional | 4.487 µs | 4.229 µs |
| FindMarkedTypes | 1 | Missing | 4.451 µs | 4.228 µs |
| FindMarkedTypes | 3 | Marked | 909.119 µs | 853.346 µs |
| FindMarkedTypes | 3 | Additional | 945.243 µs | 878.881 µs |
| FindMarkedTypes | 3 | Missing | 925.940 µs | 878.351 µs |
| LoadMarkedTypes | 1 | Marked | 4.152 µs | 4.020 µs |
| LoadMarkedTypes | 1 | Additional | 4.294 µs | 3.999 µs |
| LoadMarkedTypes | 1 | Missing | 4.186 µs | 4.043 µs |
| LoadMarkedTypes | 3 | Marked | 918.921 µs | 853.982 µs |
| LoadMarkedTypes | 3 | Additional | 945.471 µs | 877.534 µs |
| LoadMarkedTypes | 3 | Missing | 929.965 µs | 877.063 µs |
| ResolveFullName | 1 | Marked | 4.568 µs | 0.648 µs |
| ResolveFullName | 1 | Additional | 4.726 µs | 0.410 µs |
| ResolveFullName | 1 | Missing | 4.813 µs | 0.314 µs |
| ResolveFullName | 3 | Marked | 926.840 µs | 0.644 µs |
| ResolveFullName | 3 | Additional | 963.041 µs | 1.045 µs |
| ResolveFullName | 3 | Missing | 929.849 µs | 0.966 µs |
| ResolveSimpleName | 1 | Marked | 5.367 µs | 5.057 µs |
| ResolveSimpleName | 1 | Additional | 5.531 µs | 5.171 µs |
| ResolveSimpleName | 1 | Missing | 5.108 µs | 5.799 µs |
| ResolveSimpleName | 3 | Marked | 945.525 µs | 885.520 µs |
| ResolveSimpleName | 3 | Additional | 936.999 µs | 884.849 µs |
| ResolveSimpleName | 3 | Missing | 859.216 µs | 881.586 µs |

The full-name and fresh-config results show substantial improvements in these workloads. Two-worker discovery was slower in this run; it includes worker scheduling and synchronization and does not isolate lock overhead. Full BenchmarkDotNet reports include allocations and error estimates.

## Running

Run from the `test-benchmark` directory on the same machine, SDK, runtime and configuration, preferably alternating the two commands:

```powershell
dotnet run -c Release --project BenchmarkSuiteProject -- --filter '*' --job medium --artifacts BenchmarkSuiteProject\BenchmarkDotNet.Artifacts
dotnet run -c Release --project BenchmarkSuitePublished -- --filter '*' --job medium --artifacts BenchmarkSuitePublished\BenchmarkDotNet.Artifacts
```

Use `--filter '*WarmCustomTypesBenchmarks*' --job short` for the short-run warm-provider table. A full medium run takes longer than five minutes.

Pass BenchmarkDotNet options after `--`, e.g. `--filter '*DefaultResolveBenchmarks.ResolveFullName*' --job short`. Results are separate reports, not an automatic ratio; compare matching methods and parameter values. Avoid concurrent runs and record the commit, OS, SDK, runtime and reports. The default-provider benchmarks scan the assemblies loaded in each benchmark process; loaded-assembly sets and reflection caches can differ between library versions and runs. Abstract-provider workloads explicitly fix one or three assemblies. Resolution parameters isolate annotated, additional and missing types; discovery methods repeat for each name parameter. Setup checks expected types and caching outside timed operations.

`ColdCustomTypesBenchmarks` uses a fresh provider per iteration and `ParsingBenchmarks.FreshConfig` a fresh parsing config; iteration setup forces one invocation per iteration. These are provider/config-cache-cold, **not** process-cold: JIT, runtime reflection and OS caches may already be warm. Warm benchmarks prime the provider/config; cache-disabled cases deliberately rescan. The parsing expressions use predefined types/operations without custom types. Full-name hit, additional-type hit and miss cases exercise direct lookup. Parsing and extension methods cover the scenarios behind #1011; full-name lookup covers #1012.

`DiscoveryContentionBenchmarks` measures one round of cache-disabled `GetCustomTypes` calls on one or two dedicated, prestarted workers with separate providers. Startup and two priming rounds are outside measurement; each timed round includes barrier coordination, scheduling and completion of all scans. The two-worker case can contend on #1009's discovery lock, but does not guarantee simultaneous execution or isolate lock overhead. Results are wall-clock time per round, not per-call latency or proof of synchronization correctness. Worker results and exceptions are checked outside timed calls; synchronization waits are bounded. The memory diagnoser is intentionally omitted because it cannot attribute allocations on the worker threads. Use the existing concurrency tests for correctness. Short jobs are indicative and can be noisy, particularly for one-invocation iterations.
