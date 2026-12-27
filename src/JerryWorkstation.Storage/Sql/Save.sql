UPDATE projects
SET name = $name, updated_at = $updatedAt, document = $document, revision = $revision
WHERE id = $id AND revision = $expected;
