CREATE TABLE IF NOT EXISTS projects (
    id         TEXT PRIMARY KEY NOT NULL,
    name       TEXT NOT NULL,
    updated_at INTEGER NOT NULL, -- UTC ticks
    document   TEXT NOT NULL,
    revision   INTEGER NOT NULL DEFAULT 1 CHECK (revision > 0)
);

CREATE INDEX IF NOT EXISTS projects_recent ON projects(updated_at DESC, id);
