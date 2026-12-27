INSERT INTO projects (id, name, updated_at, document, revision)
VALUES ($id, $name, $updatedAt, $document, $revision)
ON CONFLICT(id) DO NOTHING;
