using System.Globalization;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Contracts.Study;

namespace Companion.Desktop.Features.Review;

internal sealed partial class ReviewViewModel : ObservableObject
{
    private readonly LocalBrokerClient client = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NextExam), nameof(LastExam), nameof(DueRetests))]
    private ReviewOverview? overview;

    [ObservableProperty] private StudyChapter? selectedChapter;
    [ObservableProperty] private ChapterRevision? revision;
    [ObservableProperty] private PendingNote? pendingNote;
    [ObservableProperty] private ConceptRevision? selectedConcept;
    [ObservableProperty] private ConceptRevision? mergeSource;
    [ObservableProperty] private ConceptQuestion? topicQuestion;
    [ObservableProperty] private ChapterTopic? selectedTopic;
    [ObservableProperty] private StudySubject? setupSubject;
    [ObservableProperty] private StudySubject? examSubject;
    [ObservableProperty] private string chapterTitle = "";
    [ObservableProperty] private string syllabusTopics = "";
    [ObservableProperty] private string notebookPage = "";
    [ObservableProperty] private string examName = "";
    [ObservableProperty] private string reportAt = "";
    [ObservableProperty] private string readAt = "";
    [ObservableProperty] private string writeAt = "";
    [ObservableProperty] private string endAt = "";
    [ObservableProperty] private string examSource = "";
    [ObservableProperty] private bool examVerified;
    [ObservableProperty] private string status = "";

    public string NextExam
    {
        get
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            ExamEntry? upcoming = Overview?.Exams.FirstOrDefault(exam => Parse(exam.Write) >= now);
            if (upcoming is null)
                return "No upcoming verified exams. Add registered papers in Study setup.";

            DateTime today = now.ToOffset(TimeSpan.FromMinutes(330)).Date;
            DateTime examDay = Parse(upcoming.Write).ToOffset(TimeSpan.FromMinutes(330)).Date;
            int days = (examDay - today).Days;
            return days == 0 ? $"{upcoming.Name} is today" : $"{days} days until {upcoming.Name}";
        }
    }

    public string LastExam => Overview?.Exams.LastOrDefault() is { } exam
        ? $"Last registered paper · {exam.Name} · {IndiaTime(exam.Write)}"
        : "";

    public RetestDisplay[] DueRetests => Overview?.Retests
        .Where(item => Parse(item.DueAt) <= DateTimeOffset.UtcNow)
        .Select(item => new RetestDisplay(item.FreshReference, IndiaTime(item.DueAt))).ToArray() ?? [];

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        string? chapterId = SelectedChapter?.Id;
        await RunAsync(async () =>
        {
            Overview = await QueryAsync<ReviewOverview>(ReviewOperations.Overview, new { }, cancellationToken);
            SelectedChapter = Overview.Chapters.FirstOrDefault(ch => ch.Id == chapterId) ?? Overview.Chapters.FirstOrDefault();
            await LoadSelectedAsync(cancellationToken);
        });
    }

    [RelayCommand]
    private Task LoadChapterAsync(CancellationToken token) => RunAsync(() => LoadSelectedAsync(token));

    [RelayCommand]
    private Task SaveChapterAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.SaveChapter, SetupSubject is { } subject
            ? new SaveChapterInput(Guid.NewGuid(), subject.Id, ChapterTitle,
                SyllabusTopics.Split(['\r','\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            : null, "Select a registered subject.", token);

    [RelayCommand]
    private Task ResolveNoteAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.ResolveNote,
            SelectedChapter is { } chapter && PendingNote is { } note
                ? new ResolveNoteInput(Guid.NewGuid(), note.Id, chapter.Id) : null,
            "Select a pending note and its chapter.", token);

    [RelayCommand]
    private Task ConfirmNotebookAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.ConfirmNotebook,
            SelectedConcept is { } concept ? new ConfirmNotebookInput(Guid.NewGuid(), concept.Id, NotebookPage) : null,
            "Select the concept you wrote in your notebook.", token);

    [RelayCommand]
    private Task SaveExamAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.SaveExam, ExamVerified && ExamSubject is { } subject
            ? new SaveExamInput(Guid.NewGuid(), subject.Id, ExamName, ReportAt, ReadAt, WriteAt, EndAt, ExamSource) : null,
            "Select a subject and confirm that the listed times match the official source.", token);

    [RelayCommand]
    private Task MergeConceptsAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.MergeConcepts,
            MergeSource is { } source && SelectedConcept is { } target
                ? new MergeConceptsInput(Guid.NewGuid(), source.Id, target.Id) : null,
            "Select the concept to merge and the concept to keep.", token);

    [RelayCommand]
    private Task LinkTopicAsync(CancellationToken token) =>
        SaveAndRefreshAsync(ReviewOperations.LinkTopic,
            SelectedConcept is { } concept && TopicQuestion is { } question && SelectedTopic is { } topic
                ? new TopicLinkInput(Guid.NewGuid(), concept.Id, question.Id, topic.Id) : null,
            "Select a concept, its source question and a syllabus topic.", token);

    private async Task SaveAndRefreshAsync(string operation, object? input, string missing, CancellationToken token)
    {
        if (input is null)
        {
            Status = missing;
            return;
        }

        if (await RunAsync(async () => { await QueryAsync<ReviewId>(operation, input, token); }))
            await RefreshAsync(token);
    }

    private async Task LoadSelectedAsync(CancellationToken token)
    {
        StudyChapter? selected = SelectedChapter;
        ChapterRevision? stored = selected is null ? null : await QueryAsync<ChapterRevision>(
            RevisionOperations.ChapterRevision, new ChapterRevisionInput(selected.Id, null), token);
        var concepts = new List<ConceptRevision>(stored?.Concepts ?? []);
        while (stored is { NextCursor: { } next } && selected?.Id == SelectedChapter?.Id)
        {
            stored = await QueryAsync<ChapterRevision>(RevisionOperations.ChapterRevision, new ChapterRevisionInput(selected!.Id, next), token);
            concepts.AddRange(stored.Concepts);
        }
        if (selected?.Id == SelectedChapter?.Id)
            Revision = stored is null ? null : stored with { Concepts = [.. concepts] };
    }

    private async Task<T> QueryAsync<T>(string operation, object data, CancellationToken token)
    {
        StudyReply reply = await client.SendStudyAsync(operation, data, token);
        if (reply.Error is { } error)
            throw new ReviewException(error.Message);
        return reply.Data is { } payload && payload.Deserialize<T>(FixtureProtocol.Json) is { } value
            ? value : throw new ReviewException("The local broker did not return data.");
    }

    private async Task<bool> RunAsync(Func<Task> work)
    {
        try
        {
            await work();
            Status = "";
            return true;
        }
        catch (ReviewException exception)
        {
            Status = exception.Message;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or JsonException or UnauthorizedAccessException or OperationCanceledException)
        {
            Status = "Local study profile is unavailable. Refresh after reconnecting.";
        }
        return false;
    }

    private static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    public static string IndiaTime(string value) =>
        Parse(value).ToOffset(TimeSpan.FromMinutes(330)).ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    private sealed class ReviewException(string message) : Exception(message);
}

internal sealed record RetestDisplay(string Reference, string Due);
