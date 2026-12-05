# Sync Protocol (design intent — not implemented)
Offline-first, operation-based. Planned elements: durable local outbox; durable incoming-operation tracking; idempotent operations keyed by client operation id; server-assigned monotonically increasing revisions; WebSocket live delivery; REST history recovery from a revision cursor; field-level deterministic merge with explicit conflict records for concurrent edits to the same field (no blanket last-write-wins); reconnect + catch-up.
Detailed message formats will be specified before `Tempo.Sync.Protocol` is implemented.
