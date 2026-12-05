# Database
SQLite via Microsoft.Data.Sqlite; file at `%LOCALAPPDATA%/Tempo/tempo.db`. `STRICT` tables.

## Migrations
Embedded `Migrations/NNNN_name.sql`, applied in ordinal order, each in a transaction, recorded in `schema_migrations`. Never edit an applied migration; add a new one.

## Schema v1
- `calendars(id, name, color_hex, time_zone_id)`
- `events(id, calendar_id, title, notes, location, timing_kind, start_utc_ms, end_utc_ms, tz_id, start_date, end_date, revision, created_ms, updated_ms)`
  - `timing_kind` 0 = timed (utc ms + tz), 1 = all-day (ISO dates, inclusive end).
  - Partial indexes for timed and all-day range queries.

## Planned
Outbox, incoming-operation log, sync cursor, recurrence rules/exceptions (see ROADMAP).
