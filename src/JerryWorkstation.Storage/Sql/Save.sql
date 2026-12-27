INSERT INTO projects (id, name, updated_at, document)
VALUES ($id, $name, $updatedAt, $document)
ON CONFLICT(id) DO UPDATE SET
    name       = excluded.name,
    updated_at = excluded.updated_at,
    document   = excluded.document;
