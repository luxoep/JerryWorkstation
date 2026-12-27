CREATE TABLE projects (
    id TEXT PRIMARY KEY NOT NULL,
    name TEXT NOT NULL,
    updated_at INTEGER NOT NULL,
    document TEXT NOT NULL
);

INSERT INTO projects (id, name, updated_at, document) VALUES ($id, $name, 1234, $document);
