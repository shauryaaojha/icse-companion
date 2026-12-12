using System.IO.Pipes;
using System.Text.Json;
using Companion.Contracts.Diagnostics;

namespace Companion.Service.Diagnostics;

internal sealed class FixturePipeServer
{
    private const int MaximumReceipts = 10_000;
    private readonly Dictionary<Guid, long> receipts = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream(
                FixtureProtocol.PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

            try
            {
                await pipe.WaitForConnectionAsync(cancellationToken);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(3));
                FixtureRequest request = await JsonPipeFrames.ReadAsync<FixtureRequest>(pipe, deadline.Token);
                await JsonPipeFrames.WriteAsync(pipe, Handle(request), deadline.Token);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or JsonException or OperationCanceledException)
            {
                // Abandon incomplete diagnostic connections and accept the next client.
            }
        }
    }

    private FixtureResponse Handle(FixtureRequest request)
    {
        if (request.Version != FixtureProtocol.Version)
            return Fail(request, "UPGRADE_REQUIRED", "Unsupported diagnostic version.");

        if (request.CorrelationId == Guid.Empty || request.Payload is null)
            return Fail(request, "INVALID_INPUT", "A correlation ID and payload are required.");

        if (request.Operation == FixtureProtocol.ReadStatus && request.Payload.RequestId is null)
            return Success(request, receipts.Count, null);

        if (request.Operation != FixtureProtocol.WriteReceipt || request.Payload.RequestId is not Guid id || id == Guid.Empty)
            return Fail(request, "INVALID_INPUT", "Unknown diagnostic operation or invalid request ID.");

        if (receipts.TryGetValue(id, out long revision))
            return Success(request, revision, id);

        if (receipts.Count == MaximumReceipts)
            return Fail(request, "TEMPORARY_UNAVAILABLE", "Restart the diagnostic fixture to clear its receipts.");

        revision = receipts.Count + 1;
        receipts.Add(id, revision);
        return Success(request, revision, id);
    }

    private static FixtureResponse Success(FixtureRequest request, long revision, Guid? requestId) =>
        new(request.CorrelationId, revision, new FixtureResult(requestId, "fixture"), null);

    private FixtureResponse Fail(FixtureRequest request, string code, string message) =>
        new(request.CorrelationId, receipts.Count, null, new FixtureError(code, message));
}
