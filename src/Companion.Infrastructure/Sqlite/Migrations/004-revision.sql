CREATE TABLE concept (
    id INTEGER PRIMARY KEY,
    chapter_id INTEGER NOT NULL REFERENCES chapter(id),
    title_key TEXT NOT NULL,
    title TEXT NOT NULL,
    note_text TEXT NOT NULL,
    UNIQUE(chapter_id,title_key)
) STRICT;

CREATE TABLE concept_source (
    concept_id INTEGER NOT NULL REFERENCES concept(id),
    question_id INTEGER NOT NULL REFERENCES question(id),
    PRIMARY KEY(concept_id,question_id)
) STRICT;
CREATE INDEX concept_source_question ON concept_source(question_id,concept_id);

CREATE TABLE concept_variation (
    id INTEGER PRIMARY KEY,
    concept_id INTEGER NOT NULL REFERENCES concept(id),
    question_id INTEGER NOT NULL REFERENCES question(id),
    variation_key TEXT NOT NULL,
    note_text TEXT NOT NULL,
    UNIQUE(concept_id,variation_key)
) STRICT;

CREATE TABLE concept_notebook (
    concept_id INTEGER PRIMARY KEY REFERENCES concept(id),
    page_label TEXT,
    handwritten_at TEXT
) STRICT;

CREATE TABLE pending_mapping (
    id INTEGER PRIMARY KEY,
    subject_id INTEGER NOT NULL REFERENCES subject(id),
    question_id INTEGER NOT NULL REFERENCES question(id),
    proposed_chapter_id INTEGER REFERENCES chapter(id),
    title TEXT,
    note_text TEXT NOT NULL,
    variation TEXT,
    notebook_page TEXT
) STRICT;
CREATE INDEX pending_mapping_subject ON pending_mapping(subject_id,id);

CREATE TABLE question_topic (
    question_id INTEGER NOT NULL REFERENCES question(id),
    topic_id INTEGER NOT NULL REFERENCES syllabus_topic(id),
    PRIMARY KEY(question_id,topic_id)
) STRICT;
CREATE INDEX question_topic_topic ON question_topic(topic_id,question_id);

CREATE TABLE attempt (
    id INTEGER PRIMARY KEY,
    session_id INTEGER NOT NULL REFERENCES session(id),
    question_id INTEGER REFERENCES question(id),
    retest_id INTEGER REFERENCES retest(id),
    assistance TEXT NOT NULL CHECK(assistance IN ('guided','independent')),
    hint_count INTEGER NOT NULL CHECK(hint_count>=0),
    outcome TEXT NOT NULL CHECK(outcome IN ('correct','partial','incorrect','unscored')),
    elapsed_ms INTEGER CHECK(elapsed_ms>=0),
    earned_hundredths INTEGER CHECK(earned_hundredths>=0),
    possible_hundredths INTEGER CHECK(possible_hundredths>0),
    rubric_source TEXT,
    feedback TEXT,
    submitted_at TEXT NOT NULL,
    CHECK(question_id IS NOT NULL OR retest_id IS NOT NULL),
    CHECK((earned_hundredths IS NULL)=(possible_hundredths IS NULL)),
    CHECK(earned_hundredths<=possible_hundredths),
    CHECK(earned_hundredths IS NULL OR rubric_source IS NOT NULL),
    CHECK(assistance<>'independent' OR hint_count=0)
) STRICT;
CREATE INDEX attempt_question ON attempt(question_id,submitted_at DESC);
CREATE INDEX attempt_session ON attempt(session_id,id);
CREATE INDEX attempt_retest ON attempt(retest_id,id);

CREATE TABLE mistake (
    id INTEGER PRIMARY KEY,
    attempt_id INTEGER NOT NULL REFERENCES attempt(id),
    concept_id INTEGER REFERENCES concept(id),
    category TEXT NOT NULL,
    missed_point TEXT,
    correction TEXT NOT NULL
) STRICT;
CREATE INDEX mistake_attempt ON mistake(attempt_id,id);

CREATE TABLE retest (
    id INTEGER PRIMARY KEY,
    mistake_id INTEGER NOT NULL REFERENCES mistake(id),
    concept_id INTEGER REFERENCES concept(id),
    fresh_reference TEXT NOT NULL,
    due_at TEXT NOT NULL,
    state TEXT NOT NULL CHECK(state IN ('due','completed'))
) STRICT;
CREATE UNIQUE INDEX retest_pending_mistake ON retest(mistake_id) WHERE state='due';
CREATE INDEX retest_due ON retest(state,due_at);
CREATE INDEX retest_concept ON retest(concept_id,state,due_at);
