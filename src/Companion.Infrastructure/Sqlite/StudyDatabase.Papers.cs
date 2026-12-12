using System.Globalization;
using System.Text.Json;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply Register(RegisterPaperInput input) =>
        Write(StudyOperations.RegisterPaper, input.RequestId, input, (c, tx) => Register(c, tx, input));

    private static RegisteredPaper Register(SqliteConnection c, SqliteTransaction tx, RegisterPaperInput input)
    {
        long subject = ParseId(input.SubjectId, "subjectId");
        Require(OptionalScalar(c, tx, """
            SELECT 1 FROM enrollment WHERE student_id=1 AND subject_id=$subject AND is_active=1;
            """, ("$subject", subject)) is not null, "NOT_FOUND", "Subject is not actively registered.");
        Require(input.IndexingStatus is "partial" or "confirmed", "INVALID_INPUT", "Invalid indexing status.");
        Require(input.QuestionRefs is { Length: <= 100 }, "INVALID_INPUT", "Supply at most 100 question references.");
        Require(input.PageIssues is null or { Length: <= 100 }, "INVALID_INPUT", "Supply at most 100 page issues.");

        string? publisher = Clean(input.Publisher, 100, "publisher");
        string? edition = Clean(input.Edition, 100, "edition");
        string? label = Clean(input.SetLabel, 100, "setLabel");
        long? paper = null;
        if (input.ChosenPaperId is not null)
        {
            paper = ParseId(input.ChosenPaperId, "chosenPaperId");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM paper WHERE id=$paper AND subject_id=$subject AND purpose='practice';
                """, ("$paper", paper.Value), ("$subject", subject)) is not null, "NOT_FOUND", "Practice paper was not found.");
        }

        string outcome = "existing";
        if (paper is null)
        {
            Require(publisher is not null && edition is not null && label is not null, "AMBIGUOUS",
                "Confirm publisher, edition and set label, or choose an existing paper ID.");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM mock_reservation WHERE subject_id=$subject AND label=$label COLLATE NOCASE;
                """, ("$subject", subject), ("$label", label!)) is null, "FORBIDDEN",
                "The registered label belongs to a paper reserved for a mock.");
            string key = JsonSerializer.Serialize(new[] { publisher, edition, label }.Select(value => value!.ToUpperInvariant()));
            paper = (long?)OptionalScalar(c, tx, """
                SELECT id FROM paper WHERE subject_id=$subject AND canonical_key=$key AND purpose='practice';
                """, ("$subject", subject), ("$key", key));
            if (paper is null)
            {
                Require(OptionalScalar(c, tx, """
                    SELECT 1 FROM paper WHERE subject_id=$subject AND canonical_key=$key;
                    """, ("$subject", subject), ("$key", key)) is null, "FORBIDDEN", "Practice paper cannot be registered.");
                paper = (long)RunScalar(c, tx, """
                    INSERT INTO paper(subject_id,canonical_key,set_label,purpose,indexing_status,publisher,edition)
                    VALUES($subject,$key,$label,'practice',$status,$publisher,$edition) RETURNING id;
                    """, ("$subject", subject), ("$key", key), ("$label", label!), ("$status", input.IndexingStatus),
                    ("$publisher", publisher!), ("$edition", edition!));
                outcome = "created";
            }
        }

        long paperId = paper.Value;
        var refs = new Dictionary<string, QuestionReference>(StringComparer.Ordinal);
        foreach (QuestionReference? item in input.QuestionRefs!)
        {
            Require(item is not null, "INVALID_INPUT", "Question reference is missing.");
            string key = QuestionKey(item!.Key);
            Require(refs.TryAdd(key, item), "INVALID_INPUT", "Duplicate question key in this batch.");
            Require(item.MarksPossible is null or >= 0 and <= 1000, "INVALID_INPUT", "Invalid question marks.");
            string? locator = Clean(item.SourceLocator, 200, "sourceLocator");
            Run(c, tx, """
                INSERT INTO question(paper_id,question_key,source_locator,marks_possible,compulsory)
                VALUES($paper,$key,$locator,$marks,$compulsory)
                ON CONFLICT(paper_id,question_key) DO UPDATE SET
                  source_locator=COALESCE(excluded.source_locator,question.source_locator),
                  marks_possible=COALESCE(excluded.marks_possible,question.marks_possible),
                  compulsory=MAX(question.compulsory,excluded.compulsory);
                """, ("$paper", paperId), ("$key", key), ("$locator", Db(locator)),
                ("$marks", Db(item.MarksPossible)), ("$compulsory", item.Compulsory));
        }

        foreach (var (key, item) in refs)
        {
            if (item.ParentKey is null)
                continue;

            string parentKey = QuestionKey(item.ParentKey);
            Require(key.StartsWith(parentKey + ".", StringComparison.Ordinal), "INVALID_INPUT",
                "Use child keys such as 2.a for parent 2.");
            var parent = OptionalScalar(c, tx, "SELECT id FROM question WHERE paper_id=$paper AND question_key=$key;",
                ("$paper", paperId), ("$key", parentKey));
            Require(parent is long, "INVALID_INPUT", "Parent question is missing.");
            Run(c, tx, """
                UPDATE question SET parent_id=$parent WHERE paper_id=$paper AND question_key=$key;
                """, ("$parent", parent!), ("$paper", paperId), ("$key", key));
        }

        if (input.IndexingStatus == "confirmed")
        {
            Require(input.PageIssues is not { Length: > 0 }, "INVALID_INPUT", "Unreadable pages require partial indexing.");
            Run(c, tx, "DELETE FROM paper_page_issue WHERE paper_id=$paper;", ("$paper", paperId));
        }

        foreach (PageIssue? issue in input.PageIssues ?? [])
        {
            Require(issue is { Page: >= 1 and <= 2000 }, "INVALID_INPUT", "Invalid paper issue page.");
            string? reason = Clean(issue!.Reason, 300, "reason");
            Require(reason is not null, "INVALID_INPUT", "Describe the unreadable page.");
            Run(c, tx, """
                INSERT INTO paper_page_issue VALUES ($paper,$page,$reason)
                ON CONFLICT(paper_id,page) DO UPDATE SET reason=excluded.reason;
                """, ("$paper", paperId), ("$page", issue.Page), ("$reason", reason!));
        }

        Run(c, tx, "UPDATE paper SET indexing_status=$status WHERE id=$paper;",
            ("$status", input.IndexingStatus), ("$paper", paperId));
        int count = checked((int)(long)RunScalar(c, tx, "SELECT COUNT(*) FROM question WHERE paper_id=$paper;",
            ("$paper", paperId)));
        return new(paperId.ToString(CultureInfo.InvariantCulture), outcome, count, input.IndexingStatus);
    }

    private static string QuestionKey(string? input)
    {
        string? value = Clean(input, 64, "question key");
        Require(value is not null && value.Split('.').All(part => part.Length > 0 && part.All(char.IsAsciiLetterOrDigit)),
            "INVALID_INPUT", "Use alphanumeric question keys separated by periods.");
        return value!.ToLowerInvariant();
    }
}
