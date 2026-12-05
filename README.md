# TEMPO - Time, without the friction.

Open-source (Apache-2.0), Windows-first calendar built with C#, .NET 10 and Avalonia.

> **Work in progress.** The desktop UI is a design prototype running on in-memory sample data. Persistence and sync are not wired to the UI yet. See [CHANGELOG](CHANGELOG.md) and [docs/ROADMAP.md](docs/ROADMAP.md).

![Month view](docs/screenshots/month.png)

## Current features (UI)
- Light lavender, frosted-glass design system (tokens, glass components, vector icon set): [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md)
- Month and Week views with sample events, all-day events, overlap handling, hover and selection states
- Sidebar with view navigation and a Monday-first mini-calendar (today, selection, event dots)
- New-event popover (in-memory only): title, dates/times, all-day, calendar, location, description, reminder
- Event search (Ctrl+F) and a Settings shortcuts reference
- Centralised keyboard shortcuts: Ctrl+N/F/T, Ctrl+1-4, arrows, Esc, Enter, Delete (with confirmation)
- Reduced-motion aware transitions and press/focus feedback

| Week | New event |
|---|---|
| ![Week](docs/screenshots/week.png) | ![New event](docs/screenshots/new-event.png) |
| ![Search](docs/screenshots/search.png) | ![Shortcuts](docs/screenshots/shortcuts.png) |

## Not yet done
Day and Year views (placeholders), recurrence, persistence wiring, sync, ICS, notifications, sharing.

## Build and test
Requires the .NET 10 SDK.

```
dotnet restore Tempo.slnx
dotnet build Tempo.slnx -c Release
dotnet test Tempo.slnx -c Release
dotnet run --project src/Tempo.Desktop
dotnet run -c Release --project benchmarks/Tempo.Benchmarks -- --filter "*"
```

## Layout
`src/` subsystems, `tests/` xUnit projects, `benchmarks/` BenchmarkDotNet. Dependency rules: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Implemented in milestone 1
Solution and project boundaries, enforced dependency rules, domain models (calendar, event, date-only vs zoned timing), SQLite persistence with migrations, Avalonia shell with Day/Week/Month/Year navigation (placeholder pages), light/dark theme resources, tests, benchmark baseline, CI.

## Not implemented yet
Calendar layouts, recurrence, in-memory state engine, sync (client, protocol, server), ICS, notifications, sharing. These are empty project boundaries.

