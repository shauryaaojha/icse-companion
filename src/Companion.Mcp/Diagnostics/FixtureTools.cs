using System.ComponentModel;
using System.Text.Json;
using Companion.Contracts.Diagnostics;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Companion.Mcp.Diagnostics;

[McpServerToolType]
internal sealed class FixtureTools
{
    [McpServerTool(Name = FixtureProtocol.ReadStatus)]
    [Description("Read the ICSE Companion development fixture revision. No student data is accessible.")]
    public static async Task<string> ReadStatusAsync(CancellationToken cancellationToken)
    {
        var client = new FixtureClient();
        return await RunAsync(() => client.GetStatusAsync(cancellationToken), cancellationToken);
    }

    [McpServerTool(Name = FixtureProtocol.WriteReceipt)]
    [Description("Store a synthetic, in-memory diagnostic receipt. Repeating a request ID returns its original revision.")]
    public static async Task<string> WriteReceiptAsync(
        [Description("A non-empty UUID. Reuse the same UUID for retries.")] Guid requestId,
        CancellationToken cancellationToken)
    {
        var client = new FixtureClient();
        return await RunAsync(() => client.WriteReceiptAsync(requestId, cancellationToken), cancellationToken);
    }

    private static async Task<string> RunAsync(
        Func<Task<FixtureResponse>> operation, CancellationToken cancellationToken)
    {
        try
        {
            FixtureResponse response = await operation();

            if (response.Error is { } error)
                throw new McpException(error.Message);

            return JsonSerializer.Serialize(response, FixtureProtocol.Json);
        }
        catch (Exception exception) when (
            !cancellationToken.IsCancellationRequested &&
            exception is IOException or InvalidDataException or OperationCanceledException or UnauthorizedAccessException or JsonException)
        {
            throw new McpException("The local development service is unavailable.");
        }
    }
}
