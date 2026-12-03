using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NRMusic.Services;

public class ProfileData
{
    public string Nick { get; set; } = "";
    public string Gender { get; set; } = "";
    public string? AvatarPath { get; set; }
}

public class TrackData
{
    public string Path { get; set; } = "";
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public double Seconds { get; set; }
    public bool Liked { get; set; }
    public string? CoverPath { get; set; }
}

public class PlaylistData
{
    public string Name { get; set; } = "";
    public string? CoverPath { get; set; }
    public List<string> Tracks { get; set; } = new();
}

public class AppData
{
    public ProfileData? Profile { get; set; }
    public List<TrackData> Tracks { get; set; } = new();
    public List<PlaylistData> Playlists { get; set; } = new();
    public double Volume { get; set; } = 70;
}

/// Всё хранится локально в %LOCALAPPDATA%\NRMusic.
public static class Storage
{
    public static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NRMusic");
    private static string DataFile => Path.Combine(Root, "data.json");

    public static string Folder(string name)
    {
        var dir = Path.Combine(Root, name);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static AppData Load()
    {
        try
        {
            if (File.Exists(DataFile))
                return JsonSerializer.Deserialize<AppData>(File.ReadAllText(DataFile)) ?? new AppData();
        }
        catch (Exception)
        {
            try { File.Copy(DataFile, DataFile + ".bak", true); } catch (Exception) { }
        }
        return new AppData();
    }

    public static bool Save(AppData data)
    {
        try
        {
            Directory.CreateDirectory(Root);
            var temp = DataFile + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, DataFile, true);
            return true;
        }
        catch (Exception) { return false; }
    }

    /// Копия картинки, чтобы она не пропала после перемещения оригинала.
    public static string CopyImage(string source)
    {
        var target = Path.Combine(Folder("images"), Guid.NewGuid().ToString("N") + Path.GetExtension(source));
        File.Copy(source, target);
        return target;
    }
}
