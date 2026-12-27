SELECT id, project_id, name, created_at, session
FROM recovery.snapshots ORDER BY created_at DESC, id;
