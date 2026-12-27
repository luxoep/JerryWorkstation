SELECT EXISTS (SELECT 1 FROM pragma_table_info('projects') WHERE name = 'revision');
