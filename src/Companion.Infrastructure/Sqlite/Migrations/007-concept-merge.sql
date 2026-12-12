ALTER TABLE concept ADD COLUMN merged_into_id INTEGER REFERENCES concept(id) CHECK(merged_into_id <> id);
CREATE INDEX concept_merged_into ON concept(merged_into_id) WHERE merged_into_id IS NOT NULL;
