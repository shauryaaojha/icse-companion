CREATE TABLE guardian_credential (
    id INTEGER PRIMARY KEY CHECK(id=1),
    salt BLOB NOT NULL,
    verifier BLOB NOT NULL
) STRICT;

CREATE TABLE mock_reservation (
    id INTEGER PRIMARY KEY,
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    label TEXT NOT NULL,
    reading_minutes INTEGER NOT NULL CHECK(reading_minutes BETWEEN 0 AND 60),
    writing_minutes INTEGER NOT NULL CHECK(writing_minutes BETWEEN 1 AND 300),
    UNIQUE(subject_id,label)
) STRICT;

CREATE TABLE mock_run (
    id INTEGER PRIMARY KEY,
    student_id INTEGER NOT NULL REFERENCES student(id),
    reservation_id INTEGER NOT NULL UNIQUE REFERENCES mock_reservation(id),
    started_at TEXT NOT NULL,
    reading_deadline TEXT NOT NULL,
    writing_deadline TEXT NOT NULL,
    submitted_at TEXT,
    CHECK(started_at<=reading_deadline AND reading_deadline<writing_deadline)
) STRICT;
CREATE UNIQUE INDEX mock_open_run ON mock_run(student_id) WHERE submitted_at IS NULL;

CREATE TABLE mock_score (
    run_id INTEGER PRIMARY KEY REFERENCES mock_run(id),
    earned_hundredths INTEGER NOT NULL CHECK(earned_hundredths>=0),
    possible_hundredths INTEGER NOT NULL CHECK(possible_hundredths>0),
    rubric_source TEXT NOT NULL,
    coverage TEXT NOT NULL,
    reviewed_at TEXT NOT NULL,
    CHECK(earned_hundredths<=possible_hundredths)
) STRICT;
