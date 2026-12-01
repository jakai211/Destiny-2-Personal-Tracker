using System.IO;
using System.Text.Json;
namespace DestinyCompanion;

public static class ScreenCache
{
    public static ProgressSnapshot? Load()
    {
        try
        {
            var file = Path.Combine(Settings.Folder, "completion.json");
            return File.Exists(file) ? JsonSerializer.Deserialize<ProgressSnapshot>(File.ReadAllText(file)) : null;
        }
        catch (IOException) { return null; }
        catch (JsonException) { return null; }
    }
    public static void Save(ProgressSnapshot snapshot)
    {
        Directory.CreateDirectory(Settings.Folder);
        var file = Path.Combine(Settings.Folder, "completion.json");
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(snapshot));
        File.Move(file + ".tmp", file, true);
    }
    public static void Clear()
    {
        var file = Path.Combine(Settings.Folder, "completion.json");
        if (File.Exists(file))
            File.Delete(file);
    }
}
