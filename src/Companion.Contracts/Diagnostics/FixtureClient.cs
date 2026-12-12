using System.IO.Pipes;
using System.Security.Principal;

namespace Companion.Contracts.Diagnostics;

public sealed class FixtureClient
{
    public Task<FixtureResponse> GetStatusAsync(CancellationToken cancellationToken) =>
        SendAsync(FixtureProtocol.ReadStatus, new FixturePayload(), cancellationToken);

    public Task<FixtureResponse> WriteReceiptAsync(Guid requestId, CancellationToken cancellationToken) =>
        SendAsync(FixtureProtocol.WriteReceipt, new FixturePayload(requestId), cancellationToken);

    private static async Task<FixtureResponse> SendAsync(
        string operation, FixturePayload payload, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        CancellationToken token = deadline.Token;

        using var pipe = new NamedPipeClientStream(
            ".", FixtureProtocol.PipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, TokenImpersonationLevel.Identification);
        var request = new FixtureRequest(FixtureProtocol.Version, Guid.NewGuid(), operation, payload);

        await pipe.ConnectAsync(token);
        await JsonPipeFrames.WriteAsync(pipe, request, token);
        FixtureResponse response = await JsonPipeFrames.ReadAsync<FixtureResponse>(pipe, token);

        if (response.CorrelationId != request.CorrelationId)
            throw new InvalidDataException("Unexpected correlation ID.");

        return response;
    }
}
