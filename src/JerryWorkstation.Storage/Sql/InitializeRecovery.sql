-- A null session identifies a backup. Each running editor owns one draft per project.
CREATE TABLE IF NOT EXISTS recovery.snapshots (
    id          TEXT PRIMARY KEY NOT NULL,
    project_id  TEXT NOT NULL,
    session     TEXT,
    name        TEXT NOT NULL,
    created_at  INTEGER NOT NULL,
    document    TEXT NOT NULL,
    sha256      BLOB NOT NULL,
    UNIQUE (project_id, session)
);

CREATE INDEX IF NOT EXISTS recovery.snapshots_recent ON snapshots(created_at DESC, id);
