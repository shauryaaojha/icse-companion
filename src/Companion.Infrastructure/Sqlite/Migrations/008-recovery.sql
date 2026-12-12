PRAGMA application_id = 1229148997;
CREATE TABLE restore_generation (
    id INTEGER PRIMARY KEY CHECK(id=1),
    token TEXT NOT NULL
) STRICT;
