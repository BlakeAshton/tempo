# Contributing
1. Fork, branch from `main`, keep PRs small and focused on one subsystem.
2. Build and test locally: `dotnet build Tempo.slnx` and `dotnet test Tempo.slnx`.
3. Respect dependency rules (`tests/Tempo.Architecture.Tests` enforces them).
4. New behaviour needs tests. Performance claims need BenchmarkDotNet results from a Release build with the hardware stated; never estimate numbers.
5. By contributing you agree your work is licensed under Apache-2.0.
