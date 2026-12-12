using Companion.Mcp.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args is not ["--fixture"])
{
    Console.Error.WriteLine("Use --fixture to expose the development diagnostic tools.");
    return 2;
}

HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "icse-companion-fixture", Version = "0.1.0" };
    })
    .WithStdioServerTransport()
    .WithTools<FixtureTools>();

await builder.Build().RunAsync();
return 0;
