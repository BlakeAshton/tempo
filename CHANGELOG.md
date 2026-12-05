# Changelog
Format: Keep a Changelog. Versioning: SemVer.

## [Unreleased]
### Security (prepared, pending verification)
- SQLite: replaced `Microsoft.Data.Sqlite` (bundled vulnerable `SQLitePCLRaw.lib.e_sqlite3` 2.1.11) with `Microsoft.Data.Sqlite.Core` + `SQLitePCLRaw.config.e_sqlite3` 3.0.1 + `SourceGear.sqlite3` 3.50.3 (GHSA-2m69-gcr7-jv3q).
- Pinned transitive `Tmds.DBus.Protocol` to 0.21.3 (GHSA-xrw6-gwf8-vvr9).
- Enabled NuGet Audit for transitive packages; CI vulnerability gate; runtime test for native SQLite >= 3.50.2.
- Details: docs/DEPENDENCIES.md.

### Added
- Milestone 1 foundation: solution (`Tempo.slnx`), 13 source projects, 4 test projects, benchmark project, CI workflow.
- Domain: `TempoCalendar`, `CalendarEvent`, `EventTiming` (all-day date-only / timed zoned), typed ids.
- SQLite: connection factory (WAL), embedded-migration runner, repository, `0001_initial` schema.
- Avalonia shell with navigation and light/dark theme resources.
- Docs and Apache-2.0 licence.
### Known
- Not yet verified by build/test run (no .NET SDK in authoring environment).
