using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BhoomiIQ;

public sealed record LocationSearchResult(
    string Id, string Label, string Category, string OSMType, long OSMId,
    double Latitude, double Longitude, string LocationPrecision, string SourceName,
    string SourceUrl, string Licence);

public sealed class LocationSearch(HttpClient http, ILogger<LocationSearch> logger)
{
    private static readonly ConcurrentDictionary<string, (DateTimeOffset Expires, IReadOnlyList<LocationSearchResult> Results)> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static DateTimeOffset LastRequest = DateTimeOffset.MinValue;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string Endpoint = "https://nominatim.openstreetmap.org/search";

    public static string? Validate(string? query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 3 || query.Trim().Length > 120)
            return "Enter a location search between 3 and 120 characters.";
        return null;
    }

    public async Task<IReadOnlyList<LocationSearchResult>> Search(string query, CancellationToken ct)
    {
        var key = query.Trim();
        if (Cache.TryGetValue(key, out var cached) && cached.Expires > DateTimeOffset.UtcNow)
            return cached.Results;

        await RequestGate.WaitAsync(ct);
        try
        {
            if (Cache.TryGetValue(key, out cached) && cached.Expires > DateTimeOffset.UtcNow)
                return cached.Results;
            var wait = TimeSpan.FromSeconds(1) - (DateTimeOffset.UtcNow - LastRequest);
            if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);

            var url = $"{Endpoint}?q={Uri.EscapeDataString(key)}&format=jsonv2&limit=8&addressdetails=1&bounded=1&viewbox=76.15%2C12.65%2C77.0%2C12.05";
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            LastRequest = DateTimeOffset.UtcNow;
            response.EnsureSuccessStatusCode();
            var rows = await response.Content.ReadFromJsonAsync<List<NominatimRow>>(JsonOptions, ct) ?? [];
            var results = rows.Select(row =>
            {
                if (!double.TryParse(row.Lat, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
                    !double.TryParse(row.Lon, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon) ||
                    !Research.InCoverage(lat, lon)) return null;
                var type = row.Type ?? row.Addresstype ?? "place";
                var category = row.Category ?? "place";
                return new LocationSearchResult($"{row.OsmType}:{row.OsmId}", row.DisplayName ?? key,
                    category, row.OsmType ?? "unknown", row.OsmId, lat, lon,
                    type is "house" or "building" ? "Approximate" : "Area",
                    "OpenStreetMap contributors", $"https://www.openstreetmap.org/{row.OsmType}/{row.OsmId}",
                    "Open Database Licence (ODbL)");
            }).Where(x => x is not null).Cast<LocationSearchResult>()
              .DistinctBy(x => x.Id).Take(8).ToArray();
            Cache[key] = (DateTimeOffset.UtcNow.AddMinutes(15), results);
            return results;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "OpenStreetMap location search failed.");
            throw;
        }
        finally { RequestGate.Release(); }
    }

    private sealed class NominatimRow
    {
        [JsonPropertyName("osm_type")] public string? OsmType { get; init; }
        [JsonPropertyName("osm_id")] public long OsmId { get; init; }
        [JsonPropertyName("lat")] public string? Lat { get; init; }
        [JsonPropertyName("lon")] public string? Lon { get; init; }
        [JsonPropertyName("display_name")] public string? DisplayName { get; init; }
        [JsonPropertyName("category")] public string? Category { get; init; }
        [JsonPropertyName("type")] public string? Type { get; init; }
        [JsonPropertyName("addresstype")] public string? Addresstype { get; init; }
    }
}
