using System.Net.Http;
using System.Text.Json;

namespace WinSnow.Services;

public sealed class WeatherService : IDisposable
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    // WMO Weather interpretation codes for snow:
    // 71, 73, 75: Snow fall (slight, moderate, heavy)
    // 77: Snow grains
    // 85, 86: Snow showers (slight, heavy)
    private static readonly HashSet<int> SnowCodes = [71, 73, 75, 77, 85, 86];

    private readonly System.Threading.Timer _timer;
    private readonly Func<string> _getLocation;
    private readonly Func<bool> _isEnabled;
    private readonly Action<bool, string> _onResult;

    public WeatherService(Func<bool> isEnabled, Func<string> getLocation, Action<bool, string> onResult)
    {
        _isEnabled = isEnabled;
        _getLocation = getLocation;
        _onResult = onResult;
        _timer = new System.Threading.Timer(_ => _ = CheckNowAsync(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public void UpdateSchedule()
    {
        if (_isEnabled())
            _timer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(15));
        else
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
    }

    public async Task<(bool IsSnowing, string Summary)> CheckNowAsync()
    {
        try
        {
            var (lat, lon, label) = await ResolveCoordinatesAsync(_getLocation());
            string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current=weather_code,temperature_2m";
            using var resp = await Http.GetAsync(url);
            resp.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var current = doc.RootElement.GetProperty("current");
            int code = current.GetProperty("weather_code").GetInt32();
            double temp = current.GetProperty("temperature_2m").GetDouble();

            bool snowing = SnowCodes.Contains(code);
            string summary = $"{label}: {temp:0.#}°C — {(snowing ? "Snowing!" : $"No snow (WMO {code})")}";
            _onResult(snowing, summary);
            return (snowing, summary);
        }
        catch (Exception ex)
        {
            string msg = $"Weather check failed: {ex.Message}";
            _onResult(false, msg);
            return (false, msg);
        }
    }

    private static async Task<(double Lat, double Lon, string Label)> ResolveCoordinatesAsync(string city)
    {
        if (!string.IsNullOrWhiteSpace(city))
        {
            string geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city.Trim())}&count=1&language=en&format=json";
            using var resp = await Http.GetAsync(geoUrl);
            resp.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
            {
                var first = results[0];
                double lat = first.GetProperty("latitude").GetDouble();
                double lon = first.GetProperty("longitude").GetDouble();
                string name = first.GetProperty("name").GetString() ?? city;
                return (lat, lon, name);
            }
        }

        // Fallback to IP-based geolocation
        using var ipResp = await Http.GetAsync("http://ip-api.com/json/?fields=lat,lon,city");
        ipResp.EnsureSuccessStatusCode();
        using var ipDoc = JsonDocument.Parse(await ipResp.Content.ReadAsStringAsync());
        double ipLat = ipDoc.RootElement.GetProperty("lat").GetDouble();
        double ipLon = ipDoc.RootElement.GetProperty("lon").GetDouble();
        string ipCity = ipDoc.RootElement.TryGetProperty("city", out var c) ? (c.GetString() ?? "Local") : "Local";
        return (ipLat, ipLon, ipCity);
    }

    public void Dispose() => _timer.Dispose();
}
