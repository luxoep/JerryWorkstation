INSERT INTO recovery.snapshots (id, project_id, session, name, created_at, document, sha256)
VALUES ($id, $project, $session, $name, $time, $document, $hash)
ON CONFLICT(project_id, session) DO UPDATE SET
    id = excluded.id,
    name = excluded.name,
    created_at = excluded.created_at,
    document = excluded.document,
    sha256 = excluded.sha256;
