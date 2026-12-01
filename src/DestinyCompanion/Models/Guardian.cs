using System.IO;
using System.Text.Json;
namespace DestinyCompanion;

public record GuardianCharacter(string Id, string Class, int Power, long? Minutes)
{
    public string Playtime => Minutes.HasValue ? $"{Minutes.Value / 60:N0}h {Minutes.Value % 60}m" : "Unavailable";
    public override string ToString() => Class;
}
public record SocketOption(int Socket, string Name, string Description, bool CanInsert, bool Enabled, bool Inserted);
public partial class Gear
{
    public List<SocketOption> SocketOptions { get; set; } = []; public string? IconPath => IconLibrary.Find(Name, ItemType == 2 ? "armor" : "weapons");
    public string InstanceId { get; set; } = ""; public string Hash { get; set; } = ""; public string Name { get; set; } = ""; public string Kind { get; set; } = "";
    public string CharacterId { get; set; } = ""; public string Location { get; set; } = ""; public bool Equipped
    {
        get; set;
    }
    public bool Locked
    {
        get; set;
    }
    public bool Lockable
    {
        get; set;
    }
    public int TransferStatus
    {
        get; set;
    }
    public string Power { get; set; } = "Unknown"; public string Perks { get; set; } = "Not supplied"; public string Stats { get; set; } = "Not supplied"; public int ItemType
    {
        get; set;
    }
    public string Objectives { get; set; } = ""; public string Description { get; set; } = "";
    public List<string> PlugNames { get; set; } = [];
    public string Bucket { get; set; } = ""; public int ClassType { get; set; } = -1; public bool Exotic
    {
        get; set;
    }
    public string EquipmentState => Equipped ? "Equipped" : Locked ? "Locked" : "";
}
public record GuardianSnapshot(string MembershipId, int MembershipType, string Name, DateTimeOffset SyncedAt, List<GuardianCharacter> Characters, List<Gear> Items, List<string> Warnings);
public static class GuardianParser
{
    public static JsonElement At(JsonElement value, params string[] path)
    {
        foreach (var key in path)
        {
            if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(key, out value))
                return default;
        }
        return value;
    }
    public static string Text(JsonElement value, string fallback = "") => value.ValueKind == JsonValueKind.Undefined || value.ValueKind == JsonValueKind.Null ? fallback : value.ToString();
    public static int Number(JsonElement value, int fallback = 0) => int.TryParse(Text(value), out var n) ? n : fallback;
    static bool Yes(JsonElement value) => value.ValueKind == JsonValueKind.True;
    public static GuardianSnapshot Parse(JsonElement profile, JsonElement defs, JsonElement statDefs, JsonElement objectiveDefs, string member, int type, string name)
    {
        var chars = new List<GuardianCharacter>();
        var items = new List<Gear>();
        var warnings = new List<string>();
        var characters = At(profile, "characters", "data");
        if (characters.ValueKind == JsonValueKind.Object)
        foreach (var c in characters.EnumerateObject())
        {
            var cl = Number(At(c.Value, "classType"), -1) switch
            {
                0 => "Titan",
                1 => "Hunter",
                2 => "Warlock",
                _ => "Unknown class"
            };
            chars.Add(new(c.Name, cl, Number(At(c.Value, "light")), long.TryParse(Text(At(c.Value, "minutesPlayedTotal")), out var m) ? m : null));
        }
        else
            warnings.Add("Character data unavailable.");
        void ReadItems(JsonElement list, string charId, string location, bool equipped)
        {
            if (list.ValueKind != JsonValueKind.Array)
                return;
            foreach (var item in list.EnumerateArray())
            {
                var hash = Text(At(item, "itemHash"));
                var definition = At(defs, hash);
                var id = Text(At(item, "itemInstanceId"));
                var itemType = Number(At(definition, "itemType"));
                if (itemType != 2 && itemType != 3 && itemType != 12 && itemType != 26)
                    continue;
                var gear = new Gear { Hash = hash, InstanceId = id, Name = Text(At(definition, "displayProperties", "name"), "Unknown item " + hash), Description = Text(At(definition, "displayProperties", "description")), ItemType = itemType, Kind = Text(At(definition, "itemTypeDisplayName")), CharacterId = charId, Location = Number(At(item, "location")) == 4 ? location + " / Postmaster" : location, Equipped = equipped, Locked = (Number(At(item, "state")) & 1) != 0, Lockable = Yes(At(item, "lockable")), TransferStatus = Number(At(item, "transferStatus")) };
                var canEquip = At(profile, "itemComponents", "instances", "data", id, "canEquip");
                gear.CanEquip = canEquip.ValueKind is JsonValueKind.True or JsonValueKind.False ? canEquip.GetBoolean() : null;
                gear.Bucket = Text(At(definition, "inventory", "bucketTypeHash"));
                gear.ClassType = Number(At(definition, "classType"), -1);
                gear.Exotic = Number(At(definition, "inventory", "tierType")) == 6;
                gear.Power = Text(At(profile, "itemComponents", "instances", "data", id, "primaryStat", "value"), "Unknown");
                var sockets = At(profile, "itemComponents", "sockets", "data", id, "sockets");
                if (sockets.ValueKind == JsonValueKind.Array)
                {
                    var perks = new List<string>();
                    foreach (var socket in sockets.EnumerateArray())
                    {
                        var plug = At(defs, Text(At(socket, "plugHash")));
                        var label = Text(At(plug, "displayProperties", "name"));
                        if (label != "")
                        {
                            perks.Add(label + (Yes(At(socket, "isEnabled")) ? "" : " (inactive)") + " — " + Text(At(plug, "displayProperties", "description")));
                            gear.PlugNames.Add(label);
                        }
                    }
                    gear.Perks = perks.Count > 0 ? string.Join("\n\n", perks) : "No named socket plugs supplied";
                }
                if (sockets.ValueKind == JsonValueKind.Array)
                {
                    var socketIndex = 0;
                    foreach (var socket in sockets.EnumerateArray())
                    {
                        var plug = At(defs, Text(At(socket, "plugHash")));
                        var plugName = Text(At(plug, "displayProperties", "name"));
                        if (plugName != "")
                            gear.SocketOptions.Add(new(socketIndex, plugName, Text(At(plug, "displayProperties", "description")), false, Yes(At(socket, "isEnabled")), true));
                        socketIndex++;
                    }
                }
                var reusable = At(profile, "itemComponents", "reusablePlugs", "data", id, "plugs");
                if (reusable.ValueKind == JsonValueKind.Object)
                foreach (var socket in reusable.EnumerateObject())
                {
                    if (!int.TryParse(socket.Name, out var index) || socket.Value.ValueKind != JsonValueKind.Array)
                        continue;
                    foreach (var option in socket.Value.EnumerateArray())
                    {
                        var plug = At(defs, Text(At(option, "plugItemHash")));
                        var plugName = Text(At(plug, "displayProperties", "name"));
                        if (plugName != "" && !gear.SocketOptions.Any(o => o.Socket == index && o.Name == plugName))
                            gear.SocketOptions.Add(new(index, plugName, Text(At(plug, "displayProperties", "description")), Yes(At(option, "canInsert")), Yes(At(option, "enabled")), false));
                    }
                }
                var stats = At(profile, "itemComponents", "stats", "data", id, "stats");
                if (stats.ValueKind == JsonValueKind.Object)
                    gear.Stats = string.Join("\n", stats.EnumerateObject().Select(s => Text(At(statDefs, s.Name, "displayProperties", "name"), s.Name) + ": " + Text(At(s.Value, "value"))));
                var objectives = At(profile, "itemComponents", "objectives", "data", id, "objectives");
                if (objectives.ValueKind == JsonValueKind.Array)
                    gear.Objectives = string.Join("\n", objectives.EnumerateArray().Select(o => Text(At(objectiveDefs, Text(At(o, "objectiveHash")), "progressDescription"), "Objective") + ": " + Text(At(o, "progress"), "?") + " / " + Text(At(o, "completionValue"), "?") + (Yes(At(o, "complete")) ? " (complete)" : "")));
                items.Add(gear);
            }
        }
        var vault = At(profile, "profileInventory", "data", "items");
        if (vault.ValueKind == JsonValueKind.Array)
            ReadItems(vault, "", "Vault", false);
        else
            warnings.Add("Vault inventory unavailable.");
        foreach (var field in new[] { "characterInventories", "characterEquipment" })
        {
            var data = At(profile, field, "data");
            if (data.ValueKind != JsonValueKind.Object)
            {
                warnings.Add(field + " unavailable.");
                continue;
            }
            foreach (var c in data.EnumerateObject())
                ReadItems(At(c.Value, "items"), c.Name, chars.FirstOrDefault(x => x.Id == c.Name)?.Class ?? "Character", field == "characterEquipment");
        }
        return new(member, type, name, DateTimeOffset.Now, chars.OrderBy(c => c.Class == "Hunter" ? 0 : 1).ToList(), items, warnings);
    }
}
public static class GuardianCache
{
    static string FileName => Path.Combine(Settings.Folder, "guardian.json");
    public static GuardianSnapshot? Load()
    {
        try
        {
            return File.Exists(FileName) ? JsonSerializer.Deserialize<GuardianSnapshot>(File.ReadAllText(FileName)) : null;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
    }
    public static void Save(GuardianSnapshot data)
    {
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(data));
        File.Move(FileName + ".tmp", FileName, true);
    }
    public static void Clear()
    {
        if (File.Exists(FileName))
            File.Delete(FileName);
    }
}


