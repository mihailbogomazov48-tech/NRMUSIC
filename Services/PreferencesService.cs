using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NRMusic.Services;

public sealed class AppPreferences
{
    public string Theme { get; set; } = "Dark";
    public string AccentMode { get; set; } = "Artwork";
    public string SnowMode { get; set; } = "AfterFiveMinutes";
    public bool AnimationsEnabled { get; set; } = true;
    public bool CompactTracks { get; set; }
    public double LyricsFontSize { get; set; } = 18;
    public double LyricsOpacity { get; set; } = 0.96;
    public string BackgroundImage { get; set; } = "";
    public string JamendoClientId { get; set; } = "";
}

public static class PreferencesService
{
    private static readonly string FilePath = Path.Combine(Storage.Root, "preferences.json");

    public static AppPreferences Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(FilePath)) ?? new AppPreferences();
        }
        catch (Exception) { }
        return new AppPreferences();
    }

    public static bool Save(AppPreferences preferences)
    {
        try
        {
            Directory.CreateDirectory(Storage.Root);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, FilePath, true);
            return true;
        }
        catch (Exception) { return false; }
    }
}
