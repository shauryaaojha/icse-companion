ALTER TABLE paper ADD COLUMN publisher TEXT;
ALTER TABLE paper ADD COLUMN edition TEXT;
ALTER TABLE question ADD COLUMN marks_possible INTEGER CHECK (marks_possible >= 0);
ALTER TABLE question ADD COLUMN compulsory INTEGER NOT NULL DEFAULT 0 CHECK (compulsory IN (0, 1));
ALTER TABLE question_progress ADD COLUMN feedback TEXT;
ALTER TABLE question_progress ADD COLUMN correction TEXT;

CREATE TABLE paper_page_issue (
    paper_id INTEGER NOT NULL REFERENCES paper(id),
    page INTEGER NOT NULL CHECK (page BETWEEN 1 AND 2000),
    reason TEXT NOT NULL,
    PRIMARY KEY (paper_id, page)
) STRICT;
CREATE INDEX session_paper ON session(paper_id, student_id, updated_at DESC);
