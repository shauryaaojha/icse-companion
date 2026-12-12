using System.Text.Json;

namespace Companion.Contracts.Diagnostics;

public static class FixtureProtocol
{
    public const string PipeName = "ICSE.Companion.Development.v1";
    public const int Version = 1;
    public const string ReadStatus = "fixture_status";
    public const string WriteReceipt = "fixture_write_receipt";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

public sealed record FixtureRequest(int Version, Guid CorrelationId, string Operation, FixturePayload Payload);
public sealed record FixturePayload(Guid? RequestId = null);
public sealed record FixtureResponse(Guid CorrelationId, long Revision, FixtureResult? Data, FixtureError? Error);
public sealed record FixtureResult(Guid? RequestId, string Mode);
public sealed record FixtureError(string Code, string Message);
