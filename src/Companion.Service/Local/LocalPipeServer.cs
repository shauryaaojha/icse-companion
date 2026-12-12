using System.IO.Pipes;
using System.Text.Json;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Infrastructure.Sqlite;

namespace Companion.Service.Local;

internal sealed class LocalPipeServer
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        string profile = LocalProfile.DirectoryPath;
        Directory.CreateDirectory(profile);
        using var profileLock = LocalShutdown.OpenProfileLock();
        var database = new StudyDatabase(profile);
        database.Initialize();
        database.FinishPendingRestore();
        database.MaintainPractice(recover: true);

        while (!cancellationToken.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream(LocalProfile.PipeName,
                PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await WaitForConnectionAsync(pipe, database, cancellationToken);
                database.MaintainPractice();
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(3));
                LocalRequest request = await JsonPipeFrames.ReadAsync<LocalRequest>(pipe, deadline.Token);
                if (request is { Version: 1, Operation: LocalBrokerClient.ShutdownOperation, Registration: null, Payload: null }
                    && request.CorrelationId != Guid.Empty)
                {
                    await JsonPipeFrames.WriteAsync(pipe, new LocalResponse(request.CorrelationId, null, null), deadline.Token);
                    return;
                }
                LocalResponse response = Handle(database, request);
                await JsonPipeFrames.WriteAsync(pipe, response, deadline.Token);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or JsonException or OperationCanceledException)
            {
                // A closed or malformed connection leaves the broker ready for another client.
            }
        }
    }

    private static async Task WaitForConnectionAsync(NamedPipeServerStream pipe, StudyDatabase database, CancellationToken token)
    {
        Task connection = pipe.WaitForConnectionAsync(token);
        while (true)
        {
            try
            {
                await connection.WaitAsync(TimeSpan.FromSeconds(5), token);
                return;
            }
            catch (TimeoutException)
            {
                database.MaintainPractice();
            }
        }
    }

    private static LocalResponse Handle(StudyDatabase database, LocalRequest request)
    {
        if (request.Version != 1 || request.CorrelationId == Guid.Empty)
            return new(request.CorrelationId, null, "Invalid request version or ID.");

        try
        {
            if (request is { Payload: { } payload, Registration: null })
                return new(request.CorrelationId, null, null, database.ExecuteStudy(request.Operation, payload));

            switch (request)
            {
                case { Operation: LocalBrokerClient.SnapshotOperation, Registration: null }:
                    break;
                case { Operation: LocalBrokerClient.ImportOperation, Registration: { } registration }:
                    database.ImportRegistration(registration.DraftId, registration.Sequence,
                        registration.Subjects, registration.Language, registration.Electives);
                    break;
                default:
                    return new(request.CorrelationId, null, "Invalid local operation.");
            }

            StudyReadModel snapshot = database.ReadSnapshot();
            return new(request.CorrelationId, new StudySnapshot(snapshot.Revision, snapshot.Subjects,
                snapshot.PaperCount, snapshot.QuestionCount, snapshot.FinishedQuestions, snapshot.ActivePaper,
                snapshot.SessionState, snapshot.Checkpoint, snapshot.Session), null);
        }
        catch (ArgumentException exception)
        {
            return new(request.CorrelationId, null, exception.Message);
        }
        catch (Exception exception) when (exception is Microsoft.Data.Sqlite.SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new(request.CorrelationId, null, "The study database could not complete the operation.");
        }
    }
}
