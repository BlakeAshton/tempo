CREATE TABLE calendars (
    id           TEXT PRIMARY KEY NOT NULL,
    name         TEXT NOT NULL,
    color_hex    TEXT NOT NULL,
    time_zone_id TEXT NOT NULL
) STRICT;

CREATE TABLE events (
    id           TEXT PRIMARY KEY NOT NULL,
    calendar_id  TEXT NOT NULL REFERENCES calendars(id) ON DELETE CASCADE,
    title        TEXT NOT NULL,
    notes        TEXT NULL,
    location     TEXT NULL,
    timing_kind  INTEGER NOT NULL CHECK (timing_kind IN (0, 1)), -- 0 = timed, 1 = all-day
    start_utc_ms INTEGER NULL,
    end_utc_ms   INTEGER NULL,
    tz_id        TEXT NULL,
    start_date   TEXT NULL, -- ISO yyyy-MM-dd
    end_date     TEXT NULL, -- ISO yyyy-MM-dd, inclusive
    revision     INTEGER NOT NULL,
    created_ms   INTEGER NOT NULL,
    updated_ms   INTEGER NOT NULL
) STRICT;

CREATE INDEX ix_events_timed  ON events (start_utc_ms, end_utc_ms) WHERE timing_kind = 0;
CREATE INDEX ix_events_allday ON events (start_date, end_date)      WHERE timing_kind = 1;
CREATE INDEX ix_events_calendar ON events (calendar_id);
