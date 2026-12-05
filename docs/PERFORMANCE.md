# Performance
## Objectives (targets, not guarantees)
In-memory mutation ≤ 0.1 ms; indexed lookup ≤ 0.1 ms; state publication ≤ 0.1 ms; UI response next frame; navigation p95 ≤ 16.7 ms; cached load p95 ≤ 100 ms.

## Measurement rules
In-memory mutation ≠ rendering ≠ durable persistence ≠ network sync; each is measured separately.

## Benchmarks
`benchmarks/Tempo.Benchmarks` reports median (p50), p95, max and allocations (MemoryDiagnoser). p99 must be taken from BenchmarkDotNet's JSON/CSV percentile statistics. Current benchmarks are a Dictionary/record baseline, not the future state engine.

## Results
None recorded. Benchmarks have not been executed in the authoring environment (no .NET SDK). To produce results:
`dotnet run -c Release --project benchmarks/Tempo.Benchmarks -- --filter "*" --exporters json markdown`
then add hardware, OS, .NET version, commit hash, and the p50/p95/p99/max/allocation table here. Run in Release on named hardware and paste results here with the commit hash.
