using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>
/// Downloads files into the cache folder (GEO_DATA_DIR\cache). A file already in the cache is never
/// downloaded again, so reruns are offline. In offline mode a missing file is an error.
/// </summary>
public sealed class Downloader
{
    private readonly HttpClient _http;
    private readonly GeoPaths _paths;
    private readonly bool _offline;

    public Downloader(GeoPaths paths, bool offline)
    {
        _paths = paths;
        _offline = offline;
        _http = new HttpClient(new HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromMinutes(30),
        };
        // Census, Wikidata and OSM all ask for a descriptive User-Agent.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Nullref.Geolocation.DataBuilder/1.0 (+https://geolookup.cc; cdavis@nullref.io)");
    }

    public string CachePath(string relativeName) => Path.Combine(_paths.Cache, relativeName);

    /// <summary>Returns the cached file path, downloading <paramref name="url"/> first when absent.</summary>
    public async Task<string> GetFileAsync(string url, string cacheName, string? bearerToken = null, CancellationToken ct = default)
    {
        var target = CachePath(cacheName);
        if (File.Exists(target) && new FileInfo(target).Length > 0) return target;
        if (_offline) throw new FileNotFoundException($"Offline mode and '{cacheName}' is not in the cache ({_paths.Cache}).");

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var tmp = target + ".part";
        Console.WriteLine($"  downloading {System.Text.RegularExpressions.Regex.Replace(url, "(key|token)=[^&]+", "$1=***")}");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                if (!string.IsNullOrEmpty(bearerToken))
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
                using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
                resp.EnsureSuccessStatusCode();
                await using (var src = await resp.Content.ReadAsStreamAsync(ct))
                await using (var dst = File.Create(tmp))
                    await src.CopyToAsync(dst, ct);
                File.Move(tmp, target, overwrite: true);
                return target;
            }
            catch (Exception ex) when (attempt < 4 && ex is HttpRequestException or IOException or TaskCanceledException)
            {
                Console.WriteLine($"  retry {attempt} after error: {ex.Message}");
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), ct);
            }
        }
    }

    /// <summary>Same as <see cref="GetFileAsync"/> but returns the text content (used for small JSON API calls).</summary>
    public async Task<string> GetTextAsync(string url, string cacheName, string? bearerToken = null, CancellationToken ct = default)
        => await File.ReadAllTextAsync(await GetFileAsync(url, cacheName, bearerToken, ct), ct);

    public static string Sha256Of(string path)
    {
        using var s = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }
}
