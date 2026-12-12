using System.Globalization;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan InactiveGap = TimeSpan.FromSeconds(20);

    public void MaintainPractice(bool recover = false)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        MaintainPractice(c, tx, recover, forcePause: false);
        tx.Commit();
    }

    private StudyReply PauseForInactivity()
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        MaintainPractice(c, tx, recover: false, forcePause: true);
        long revision = Revision(c, tx);
        tx.Commit();
        return Success(revision, new ReviewId("1"));
    }

    private static void MaintainPractice(SqliteConnection c, SqliteTransaction tx, bool recover, bool forcePause)
    {
        using var query = Command(c, tx, """
            SELECT s.id,i.id,COALESCE(i.last_observed_at,s.updated_at) FROM session s
            LEFT JOIN session_interval i ON i.session_id=s.id AND i.ended_at IS NULL
            WHERE s.student_id=1 AND s.state IN ('active','on_break');
            """);
        long session;
        long? interval;
        string last;
        using (var row = query.ExecuteReader())
        {
            if (!row.Read())
                return;
            session = row.GetInt64(0);
            interval = row.IsDBNull(1) ? null : row.GetInt64(1);
            last = row.GetString(2);
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        DateTimeOffset seen = DateTimeOffset.TryParse(last, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var timestamp)
            ? timestamp : now;
        TimeSpan gap = now - seen;
        bool interrupted = recover || gap >= InactiveGap || gap < TimeSpan.Zero;
        if (interrupted || forcePause)
        {
            ChangeState(c, tx, session, "paused", interrupted && seen < now ? seen : now);
            Run(c, tx, "UPDATE app_revision SET revision=revision+1 WHERE id=1;");
        }
        else if (interval is { } id && gap >= HeartbeatInterval)
        {
            Run(c, tx, "UPDATE session_interval SET last_observed_at=$now WHERE id=$id;",
                ("$now", now.ToString("O")), ("$id", id));
        }
    }
}
