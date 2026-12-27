UPDATE snapshots SET document = '{}' WHERE session IS NULL;

CREATE TRIGGER refuse_backup BEFORE INSERT ON snapshots
WHEN NEW.session IS NULL BEGIN
    SELECT RAISE(ABORT, 'Backup unavailable');
END;
