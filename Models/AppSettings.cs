using System.IO;
using System.Text.Json;

namespace WinSnow.Models;

public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;
    public double SnowRate { get; set; } = 0.55;         // 0.05 .. 1.0
    public double FlakeSize { get; set; } = 0.50;        // 0.1 .. 1.0
    public double FallSpeed { get; set; } = 0.45;        // 0.1 .. 1.0
    public double DensityOpacity { get; set; } = 0.85;   // 0.2 .. 1.0
    public double Wind { get; set; } = 0.12;             // -1.0 .. 1.0
    public bool SettleOnWindows { get; set; } = true;
    public bool PileAtBottom { get; set; } = true;
    public double MaxPileHeight { get; set; } = 70.0;    // DIPs
    public bool CursorParting { get; set; } = true;
    public bool CursorShoveling { get; set; } = true;
    public bool EnableIcicles { get; set; } = true;
    public bool EnableCabin { get; set; } = true;
    public bool EnableChristmasLights { get; set; } = true;
    public bool EnableHangingStar { get; set; } = true;
    public bool EnableSounds { get; set; } = true;
    public bool MultiMonitor { get; set; } = true;
    public bool AutoWeatherEnabled { get; set; } = false;
    public string WeatherLocation { get; set; } = "";    // Optional city name; empty = IP geolocation

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WinSnow",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            var path = SettingsFilePath;
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
        }
        catch
        {
            // Fall back to defaults on corrupt settings file
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var path = SettingsFilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch
        {
            // Ignore write errors
        }
    }
}
