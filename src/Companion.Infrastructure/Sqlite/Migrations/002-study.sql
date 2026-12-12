CREATE TABLE paper (
    id INTEGER PRIMARY KEY,
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    canonical_key TEXT NOT NULL,
    set_label TEXT NOT NULL,
    purpose TEXT NOT NULL CHECK (purpose IN ('practice','mock')),
    indexing_status TEXT NOT NULL CHECK (indexing_status IN ('partial','confirmed')),
    UNIQUE (subject_id, canonical_key)
) STRICT;

CREATE TABLE question (
    id INTEGER PRIMARY KEY,
    paper_id INTEGER NOT NULL REFERENCES paper(id),
    question_key TEXT NOT NULL,
    parent_id INTEGER,
    source_locator TEXT,
    UNIQUE (paper_id, question_key),
    UNIQUE (paper_id, id),
    FOREIGN KEY (paper_id, parent_id) REFERENCES question(paper_id, id),
    CHECK (parent_id IS NULL OR parent_id <> id)
) STRICT;
CREATE INDEX question_parent ON question(paper_id, parent_id);

CREATE TABLE session (
    id INTEGER PRIMARY KEY,
    student_id INTEGER NOT NULL REFERENCES student(id),
    paper_id INTEGER NOT NULL REFERENCES paper(id),
    state TEXT NOT NULL CHECK (state IN ('active','on_break','paused','finished')),
    checkpoint_question_id INTEGER,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    updated_at TEXT NOT NULL,
    UNIQUE (paper_id, id),
    FOREIGN KEY (paper_id, checkpoint_question_id) REFERENCES question(paper_id, id)
) STRICT;
CREATE UNIQUE INDEX session_one_open ON session(student_id) WHERE state IN ('active','on_break');
CREATE INDEX session_history ON session(student_id, updated_at DESC, id DESC);

CREATE TABLE session_interval (
    id INTEGER PRIMARY KEY,
    session_id INTEGER NOT NULL REFERENCES session(id),
    kind TEXT NOT NULL CHECK (kind IN ('active','break')),
    started_at TEXT NOT NULL,
    ended_at TEXT,
    elapsed_ms INTEGER CHECK (elapsed_ms >= 0),
    CHECK ((ended_at IS NULL) = (elapsed_ms IS NULL))
) STRICT;
CREATE INDEX session_interval_session ON session_interval(session_id, started_at);
CREATE UNIQUE INDEX session_interval_one_open ON session_interval(session_id) WHERE ended_at IS NULL;

CREATE TABLE question_progress (
    paper_id INTEGER NOT NULL,
    session_id INTEGER NOT NULL,
    question_id INTEGER NOT NULL,
    stage TEXT NOT NULL CHECK (stage IN ('queued','attempting','guided','completed','needs_review')),
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    PRIMARY KEY (session_id, question_id),
    FOREIGN KEY (paper_id, session_id) REFERENCES session(paper_id, id),
    FOREIGN KEY (paper_id, question_id) REFERENCES question(paper_id, id)
) STRICT;
CREATE INDEX question_progress_question ON question_progress(paper_id, question_id);

CREATE TABLE request_receipt (
    actor_scope TEXT NOT NULL,
    request_id TEXT NOT NULL,
    operation TEXT NOT NULL,
    payload_hash TEXT NOT NULL,
    result_json TEXT NOT NULL,
    committed_revision INTEGER NOT NULL CHECK (committed_revision >= 0),
    PRIMARY KEY (actor_scope, request_id)
) STRICT;
