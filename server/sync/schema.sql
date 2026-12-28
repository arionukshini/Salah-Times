-- One row for all devices that share a code. The id is a hash, so the code itself is nowhere on the server.
CREATE TABLE IF NOT EXISTS reading (
  id TEXT PRIMARY KEY,
  version INTEGER NOT NULL,
  data TEXT NOT NULL,
  used INTEGER NOT NULL
) WITHOUT ROWID;
