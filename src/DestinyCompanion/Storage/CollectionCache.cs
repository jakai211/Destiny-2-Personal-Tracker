using System.IO;
using System.Text.Json;
namespace DestinyCompanion;

public record CollectionSnapshot(DateTimeOffset SyncedAt, List<Weapon> Weapons);
public static class CollectionCache
{
    static string PathName => Path.Combine(Settings.Folder, "collection.json");
    public static CollectionSnapshot? Load()
    {
        try
        {
            return File.Exists(PathName) ? JsonSerializer.Deserialize<CollectionSnapshot>(File.ReadAllText(PathName)) : null;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
    }
    public static void Save(CollectionSnapshot value)
    {
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(PathName + ".tmp", JsonSerializer.Serialize(value));
        File.Move(PathName + ".tmp", PathName, true);
    }
    public static void Clear()
    {
        if (File.Exists(PathName))
            File.Delete(PathName);
    }
}
