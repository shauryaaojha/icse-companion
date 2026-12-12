ALTER TABLE session_interval ADD COLUMN last_observed_at TEXT;
UPDATE session_interval
SET last_observed_at=MAX(started_at,(SELECT s.updated_at FROM session s WHERE s.id=session_interval.session_id))
WHERE ended_at IS NULL;
