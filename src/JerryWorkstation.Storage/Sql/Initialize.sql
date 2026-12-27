CREATE TABLE IF NOT EXISTS projects (
    id         TEXT PRIMARY KEY NOT NULL,
    name       TEXT NOT NULL,
    updated_at INTEGER NOT NULL, -- UTC ticks
    document   TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS projects_recent ON projects(updated_at DESC, id);
