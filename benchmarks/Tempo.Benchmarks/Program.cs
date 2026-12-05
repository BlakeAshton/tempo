using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

// Usage: dotnet run -c Release --project benchmarks/Tempo.Benchmarks -- --filter "*"
// Reports median (p50), p95, max and allocated bytes. p99 is available in the raw JSON/CSV exporters
// via the Statistics.Percentiles property; see docs/PERFORMANCE.md.
var config = DefaultConfig.Instance
    .AddColumn(StatisticColumn.Median, StatisticColumn.P95, StatisticColumn.Max);

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
