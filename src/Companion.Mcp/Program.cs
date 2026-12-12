using Companion.Mcp.Diagnostics;
using Companion.Mcp.Study;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args is not ["--fixture"] and not ["--local"])
{
    Console.Error.WriteLine("Use --local for study tools or --fixture for diagnostics.");
    return 2;
}

bool fixture = args[0] == "--fixture";
HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
var server = builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = fixture ? "icse-companion-fixture" : "icse-companion",
            Version = fixture ? "0.1.0" : "0.2.0"
        };
    })
    .WithStdioServerTransport();

if (fixture)
    server.WithTools<FixtureTools>();
else
    server.WithTools<StudyTools>().WithTools<RevisionTools>();

await builder.Build().RunAsync();
return 0;
