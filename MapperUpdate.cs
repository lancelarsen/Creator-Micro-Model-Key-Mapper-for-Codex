using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace MicroPresets;

internal sealed record MapperUpdate(string Tag, Version Number, string? Digest)
{
    const string Repo = "lancelarsen/Creator-Micro-Model-Key-Mapper-for-Codex";
    const string Asset = "CreatorMicroSetup.exe";
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(5) };
    static MapperUpdate() => Client.DefaultRequestHeaders.UserAgent.ParseAdd("CreatorMicroMapper/1.0");
    static string OptOut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CodexMicroPresets", "disable-update-checks");
    internal static bool Automatic {
        get => !File.Exists(OptOut);
        set {
            Directory.CreateDirectory(Path.GetDirectoryName(OptOut)!);
            if (value) File.Delete(OptOut);
            else File.WriteAllText(OptOut, "");
        }
    }
    internal bool Newer => Number > typeof(MapperUpdate).Assembly.GetName().Version!;
    internal static Uri Releases => new($"https://github.com/{Repo}/releases");
    internal static async Task<MapperUpdate?> Check()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var response = await Client.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest", timeout.Token);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        var release = doc.RootElement;
        string tag = release.GetProperty("tag_name").GetString() ?? "";
        if (!System.Text.RegularExpressions.Regex.IsMatch(tag, @"\Av[0-9]{4}\.[0-9]{2}\.[0-9]{2}\.[0-9]{3}\z"))
            throw new InvalidDataException("Unrecognized release version.");
        string? digest = null;
        foreach (var item in release.GetProperty("assets").EnumerateArray())
            if (item.GetProperty("name").GetString() == Asset && item.TryGetProperty("digest", out var hash))
                digest = hash.GetString();
        return new(tag, Version.Parse(tag[1..]), digest);
    }
    internal async Task Install()
    {
        if (!Newer || Digest == null) throw new InvalidDataException();
        var path = Path.Combine(Directory.CreateTempSubdirectory("CreatorMicro-").FullName, Asset);
        try {
            using var response = await Client.GetAsync($"https://github.com/{Repo}/releases/download/{Tag}/{Asset}", HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            using (var file = File.Create(path)) {
                await response.Content.CopyToAsync(file, timeout.Token);
                file.Position = 0;
                var actual = Convert.ToHexString(await SHA256.HashDataAsync(file, timeout.Token));
                if (!Digest.Equals("sha256:" + actual, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Installer verification failed.");
            }
            Process.Start(new ProcessStartInfo(path, "/SP- /SILENT /NORESTART") { UseShellExecute = true });
        } catch { File.Delete(path); throw; }
    }
}
