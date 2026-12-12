namespace Companion.Contracts.Local;

public static class MockOperations
{
    public const string Overview = "mock_overview";
    public const string ConfigureGuardian = "configure_guardian";
    public const string Reserve = "reserve_mock";
    public const string Start = "start_mock";
    public const string Submit = "submit_mock";
    public const string Backup = "guardian_backup";
    public const string Score = "score_mock";
}

public sealed record GuardianSetup(string Passphrase);
public sealed record MockReservation(Guid RequestId, string GuardianCode, string SubjectId, string Label,
    int ReadingMinutes, int WritingMinutes);
public sealed record MockStart(Guid RequestId, string ReservationId);
public sealed record MockSubmit(Guid RequestId, string RunId);
public sealed record MockMark(Guid RequestId, string GuardianCode, string RunId, decimal Earned, decimal Possible,
    string RubricSource, string Coverage);
public sealed record MockPaper(string Id, string Subject, string Label, int ReadingMinutes, int WritingMinutes);
public sealed record MockScore(decimal Earned, decimal Possible, string RubricSource, string Coverage);
public sealed record MockRun(string Id, string Paper, string Subject, string ReadingDeadline, string WritingDeadline,
    string? SubmittedAt, MockScore? Score);
public sealed record MockOverview(bool GuardianConfigured, MockPaper[] Available, MockRun? Active, MockRun[] History);

public sealed record GuardianBackup(Guid RequestId, string GuardianCode);
public sealed record SavedBackup(string Path);
