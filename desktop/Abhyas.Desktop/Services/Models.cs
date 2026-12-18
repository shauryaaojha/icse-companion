using System.Text.Json.Serialization;

namespace Abhyas.Desktop.Services;

// Mirrors the JSON from GET /api/desk/state (web/src/server/views.ts → deskState).

public sealed record DeskState
{
    public DateTimeOffset Now { get; init; }
    public string StudentName { get; init; } = "";
    public string Pledge { get; init; } = "";
    public Laptop Laptop { get; init; } = new();
    public Session? Session { get; init; }
    public Today Today { get; init; } = new();
    public ActiveBreak? ActiveBreak { get; init; }
    public PendingBreak? PendingBreak { get; init; }
    public Rules Rules { get; init; } = new();
    public List<Subject> Subjects { get; init; } = [];
    public Subject? NextExam { get; init; }
    public List<Suggestion> Suggestions { get; init; } = [];
}

public sealed record Laptop
{
    public bool Paired { get; init; }
    public bool Online { get; init; }
    public string? Name { get; init; }
}

public sealed record Session
{
    public int Id { get; init; }
    public int Slot { get; init; }
    public bool AddOn { get; init; }
    public string State { get; init; } = "";
    public string? SubjectId { get; init; }
    public string? Subject { get; init; }
    public List<ChapterRef> Chapters { get; init; } = [];
    public string? FocusNote { get; init; }
    public int PlannedMinutes { get; init; }
    public double FocusElapsedMs { get; init; }
    public bool FocusRunning { get; init; }
    public string? SnapUrl { get; init; }
}

public sealed record ChapterRef
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string? Section { get; init; }
    public string Notebook { get; init; } = "";
}

public sealed record Today
{
    public string Day { get; init; } = "";
    public double FocusMs { get; init; }
    public int CoreSessions { get; init; } = 4;
    public int CoreDone { get; init; }
    public List<TodaySession> Sessions { get; init; } = [];
    public int BreaksUsed { get; init; }
    public int BreaksEarned { get; init; }
    public int BreaksAvailable { get; init; }
    public int BreaksPerDay { get; init; } = 4;
    public bool MealUsed { get; init; }
    public int QuickUsed { get; init; }
    public int QuickPerDay { get; init; } = 3;
    public double? NextEarnInMs { get; init; }
}

public sealed record TodaySession
{
    public int Slot { get; init; }
    public bool AddOn { get; init; }
    public string State { get; init; } = "";
    public string? Subject { get; init; }
    public int Minutes { get; init; }
}

public sealed record ActiveBreak
{
    public int Id { get; init; }
    public string Kind { get; init; } = "short";
    public DateTimeOffset? StartedAt { get; init; }
    public int PlannedMinutes { get; init; }
}

public sealed record PendingBreak
{
    public int Id { get; init; }
    public string Kind { get; init; } = "short";
    public string? Reason { get; init; }
}

public sealed record Rules
{
    public int SessionMinutes { get; init; } = 120;
    public int AddOnMinutes { get; init; } = 60;
    public int ShortBreakMinutes { get; init; } = 15;
    public int MealBreakMinutes { get; init; } = 30;
    public int QuickBreakMinutes { get; init; } = 5;
    public int BreakEveryMinutes { get; init; } = 120;
    /// <summary>Process names closed during pledge and focus. Older servers do not send it; use the defaults.</summary>
    public string[] BlockedApps { get; init; } = FocusGuard.DefaultApps;
}

public sealed record Subject
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Paper { get; init; } = "";
    [JsonPropertyName("exam_at")] public DateTimeOffset? ExamAt { get; init; }
    [JsonPropertyName("days_left")] public int? DaysLeft { get; init; }
}

public sealed record Suggestion
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Status { get; init; } = "";
    public string Notebook { get; init; } = "";
}

public sealed record ActionResult
{
    public bool Ok { get; init; }
    public string? Status { get; init; }
    public string? Message { get; init; }
    public string? Error { get; init; }
    public string? Token { get; init; }
}

// Content/wisdom.json, exported from web/src/content/wisdom.ts.

public sealed record Verse
{
    public string Id { get; init; } = "";
    public string Source { get; init; } = "";
    public string Sanskrit { get; init; } = "";
    public string Meaning { get; init; } = "";
    public string ForStudy { get; init; } = "";
}

public sealed record Cheer
{
    public int AtMinute { get; init; }
    public string Text { get; init; } = "";
}

public sealed record Wisdom
{
    public List<Verse> Upanishad { get; init; } = [];
    public List<Verse> Gita { get; init; } = [];
    public Verse Meal { get; init; } = new();
    public string Pledge { get; init; } = "";
    public List<Cheer> Cheers { get; init; } = [];
}
