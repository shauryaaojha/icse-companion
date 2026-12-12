CREATE TABLE app_revision (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    revision INTEGER NOT NULL CHECK (revision >= 0)
) STRICT;
INSERT INTO app_revision VALUES (1, 0);

CREATE TABLE student (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    time_zone TEXT NOT NULL CHECK (length(trim(time_zone)) > 0)
) STRICT;
INSERT INTO student VALUES (1, 'Asia/Kolkata');

CREATE TABLE registration_import (
    draft_id TEXT PRIMARY KEY NOT NULL,
    sequence INTEGER NOT NULL UNIQUE CHECK (sequence >= 0)
) STRICT;

CREATE TABLE subject (
    id INTEGER PRIMARY KEY,
    normalized_name TEXT NOT NULL UNIQUE,
    display_name TEXT NOT NULL
) STRICT;

CREATE TABLE enrollment (
    student_id INTEGER NOT NULL REFERENCES student(id),
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    is_active INTEGER NOT NULL CHECK (is_active IN (0, 1)),
    PRIMARY KEY (student_id, subject_id)
) STRICT;
CREATE INDEX enrollment_subject ON enrollment(subject_id);

CREATE TABLE registration_choice (
    student_id INTEGER NOT NULL,
    subject_id INTEGER NOT NULL,
    kind TEXT NOT NULL CHECK (kind IN ('second_language','elective')),
    PRIMARY KEY (student_id, subject_id, kind),
    FOREIGN KEY (student_id, subject_id) REFERENCES enrollment(student_id, subject_id)
) STRICT;
CREATE UNIQUE INDEX registration_second_language ON registration_choice(student_id) WHERE kind = 'second_language';

CREATE TABLE chapter (
    id INTEGER PRIMARY KEY,
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    chapter_key TEXT NOT NULL,
    title TEXT NOT NULL,
    UNIQUE (subject_id, chapter_key)
) STRICT;

CREATE TABLE syllabus_topic (
    id INTEGER PRIMARY KEY,
    chapter_id INTEGER NOT NULL REFERENCES chapter(id),
    topic_key TEXT NOT NULL,
    title TEXT NOT NULL,
    UNIQUE (chapter_id, topic_key)
) STRICT;

CREATE TABLE exam_paper (
    id INTEGER PRIMARY KEY,
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    paper_code TEXT NOT NULL,
    report_at TEXT,
    reading_at TEXT,
    writing_at TEXT NOT NULL,
    ends_at TEXT NOT NULL,
    source TEXT NOT NULL,
    verified_at TEXT NOT NULL,
    UNIQUE (subject_id, paper_code)
) STRICT;
