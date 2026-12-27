DELETE FROM recovery.snapshots WHERE id IN (
    SELECT id FROM recovery.snapshots WHERE project_id = $project AND session IS NULL
    ORDER BY created_at DESC, rowid DESC LIMIT -1 OFFSET 10
);
