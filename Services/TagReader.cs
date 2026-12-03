using System;
using System.IO;

namespace NRMusic.Services;

public static class TagReader
{
    public static TrackData Read(string path)
    {
        var data = new TrackData
        {
            Path = path,
            Title = Path.GetFileNameWithoutExtension(path),
            Artist = "Неизвестный исполнитель"
        };
        try
        {
            using var file = TagLib.File.Create(path);
            if (!string.IsNullOrWhiteSpace(file.Tag.Title)) data.Title = file.Tag.Title;
            if (!string.IsNullOrWhiteSpace(file.Tag.FirstPerformer)) data.Artist = file.Tag.FirstPerformer;
            data.Album = file.Tag.Album ?? "";
            data.Seconds = file.Properties?.Duration.TotalSeconds ?? 0;
            if (file.Tag.Pictures.Length > 0)
            {
                var cover = Path.Combine(Storage.Folder("images"), Guid.NewGuid().ToString("N") + ".img");
                System.IO.File.WriteAllBytes(cover, file.Tag.Pictures[0].Data.Data);
                data.CoverPath = cover;
            }
        }
        catch (Exception) { /* нет тегов или файл повреждён: остаётся имя файла */ }
        return data;
    }
}
