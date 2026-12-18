using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Abhyas.Desktop.Services;

public sealed class UnpairedException : Exception;

/// <summary>Talks to the Abhyas server: /api/desk/pair, /state and /action.</summary>
public sealed class ApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly LocalStore _store;

    public ApiClient(LocalStore store)
    {
        _store = store;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Abhyas-Desktop/2.0");
    }

    public string Server => _store.Settings.Server.TrimEnd('/');

    public async Task<string?> PairAsync(string server, string code, string name)
    {
        var url = $"{server.TrimEnd('/')}/api/desk/pair";
        using var res = await _http.PostAsJsonAsync(url, new { code, name }, Json);
        var body = await res.Content.ReadFromJsonAsync<ActionResult>(Json);
        if (res.IsSuccessStatusCode && body?.Token is { Length: > 0 } token)
        {
            _store.SaveServer(server.TrimEnd('/'));
            _store.SaveToken(token);
            return null;
        }
        return body?.Message ?? $"Pairing failed ({(int)res.StatusCode}).";
    }

    public async Task<DeskState> StateAsync(CancellationToken ct = default)
    {
        using var req = Authed(HttpMethod.Get, "/api/desk/state");
        using var res = await _http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new UnpairedException();
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<DeskState>(Json, ct))!;
    }

    public async Task<ActionResult> ActAsync(string action, object? extra = null)
    {
        var payload = new Dictionary<string, object?> { ["action"] = action };
        if (extra is not null)
            foreach (var p in extra.GetType().GetProperties()) payload[p.Name] = p.GetValue(extra);
        using var req = Authed(HttpMethod.Post, "/api/desk/action");
        req.Content = JsonContent.Create(payload, options: Json);
        using var res = await _http.SendAsync(req);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new UnpairedException();
        return await res.Content.ReadFromJsonAsync<ActionResult>(Json) ?? new ActionResult();
    }

    private HttpRequestMessage Authed(HttpMethod method, string path)
    {
        var req = new HttpRequestMessage(method, Server + path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _store.Token ?? "");
        return req;
    }
}

/// <summary>Settings and the device token in %LOCALAPPDATA%\Abhyas. The token is DPAPI-encrypted.</summary>
public sealed class LocalStore
{
    public sealed record AppSettings
    {
        public string Server { get; init; } = DefaultServer;
    }

    public const string DefaultServer = "https://abhyas-kohl.vercel.app";

    // ABHYAS_HOME lets a test run keep its own settings and token.
    private static readonly string Dir = Environment.GetEnvironmentVariable("ABHYAS_HOME") is { Length: > 0 } home
        ? home
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Abhyas");
    private static readonly string SettingsFile = Path.Combine(Dir, "settings.json");
    private static readonly string TokenFile = Path.Combine(Dir, "device.bin");

    public AppSettings Settings { get; private set; } = new();
    public string? Token { get; private set; }

    public LocalStore()
    {
        Directory.CreateDirectory(Dir);
        try
        {
            if (File.Exists(SettingsFile))
                Settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile), ApiClient.Json) ?? new();
        }
        catch (Exception) { Settings = new(); }
        try
        {
            if (File.Exists(TokenFile))
            {
                var raw = System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(TokenFile), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
                Token = System.Text.Encoding.UTF8.GetString(raw);
            }
        }
        catch (Exception) { Token = null; }
    }

    public void SaveServer(string server)
    {
        Settings = Settings with { Server = server };
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(Settings, ApiClient.Json));
    }

    public void SaveToken(string token)
    {
        var enc = System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(token), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
        File.WriteAllBytes(TokenFile, enc);
        Token = token;
    }

    public void ClearToken()
    {
        Token = null;
        try { File.Delete(TokenFile); } catch (IOException) { }
    }
}
