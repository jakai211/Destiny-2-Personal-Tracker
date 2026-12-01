using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DestinyCompanion;

public record ProgressEntry(string Name, string Kind, string Status, string Mode, string Description, string Source, string Detail, string ItemHash = "");
public record ProgressSnapshot(DateTimeOffset SyncedAt, List<ProgressEntry> Entries, List<string> Warnings);
public static class ProgressRules
{
    public static string Mode(string text)
    {
        var solo = Regex.IsMatch(text, @"\bsolo\b", RegexOptions.IgnoreCase);
        var coop = Regex.IsMatch(text, @"as a fireteam|with a fireteam|full fireteam|with clanmates|with your clan|all fireteam members", RegexOptions.IgnoreCase);
        return solo && coop ? "Mixed requirements" : solo ? "Solo" : coop ? "Co-op" : "Unclassified";
    }
    public static string RecordState(int state) => state < 0 ? "Unknown" : (state & 1) != 0 ? "Redeemed" : (state & 4) == 0 ? "Complete; claim reward" : "Incomplete";
    public static bool VisibleRecord(int state) => state >= 0 && (state & 24) == 0;
}
public sealed partial class Bungie
{
    internal static string? ManifestFolderOverride;
    public async Task<JsonElement> Definitions(JsonElement paths, string table)
    {
        var path = paths.GetProperty(table).GetString()!;
        var folder = ManifestFolderOverride ?? Path.Combine(Settings.Folder, "manifest");
        Directory.CreateDirectory(folder);
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(path)));
        var file = Path.Combine(folder, key + ".json");
        var existing = Path.Combine(Settings.Folder, "manifest", key + ".json");
        if (!File.Exists(file) && File.Exists(existing))
            file = existing;
        if (!File.Exists(file))
        {
            var text = await http.GetStringAsync("https://www.bungie.net" + path);
            using var validate = JsonDocument.Parse(text);
            await File.WriteAllTextAsync(file + ".tmp", text);
            File.Move(file + ".tmp", file, true);
        }
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(file));
        return doc.RootElement.Clone();
    }
    public async Task<ProgressSnapshot> Progress(GuardianSnapshot guardian)
    {
        var profile = await Get($"Destiny2/{guardian.MembershipType}/Profile/{guardian.MembershipId}/?components=800,900", true);
        var manifest = await Get("Destiny2/Manifest/");
        var paths = manifest.GetProperty("jsonWorldComponentContentPaths").GetProperty("en");
        var defs = await Task.WhenAll(Definitions(paths, "DestinyRecordDefinition"), Definitions(paths, "DestinyCollectibleDefinition"), Definitions(paths, "DestinyObjectiveDefinition"), Definitions(paths, "DestinyPresentationNodeDefinition"));
        var entries = new List<ProgressEntry>();
        var warnings = new List<string>();
        var records = new Dictionary<string, List<JsonElement>>();
        var collectibles = new Dictionary<string, List<int>>();
        void Read(JsonElement root)
        {
            var rr = GuardianParser.At(root, "records");
            if (rr.ValueKind == JsonValueKind.Object)
            foreach (var r in rr.EnumerateObject())
            {
                if (!records.ContainsKey(r.Name))
                    records[r.Name] = [];
                records[r.Name].Add(r.Value);
            }
            var cc = GuardianParser.At(root, "collectibles");
            if (cc.ValueKind == JsonValueKind.Object)
            foreach (var c in cc.EnumerateObject())
            {
                if (!collectibles.ContainsKey(c.Name))
                    collectibles[c.Name] = [];
                collectibles[c.Name].Add(GuardianParser.Number(GuardianParser.At(c.Value, "state")));
            }
        }
        foreach (var field in new[] { "profileRecords", "profileCollectibles" })
        {
            var data = GuardianParser.At(profile, field, "data");
            if (data.ValueKind == JsonValueKind.Object)
                Read(data);
            else
                warnings.Add(field + " unavailable.");
        }
        foreach (var field in new[] { "characterRecords", "characterCollectibles" })
        {
            var data = GuardianParser.At(profile, field, "data");
            if (data.ValueKind == JsonValueKind.Object)
            foreach (var c in data.EnumerateObject())
                Read(c.Value);
        }
        foreach (var (hash, versions) in records)
        {
            var def = GuardianParser.At(defs[0], hash);
            var name = GuardianParser.Text(GuardianParser.At(def, "displayProperties", "name"));
            if (name == "")
                continue;
            var visible = versions.Where(v => ProgressRules.VisibleRecord(GuardianParser.Number(GuardianParser.At(v, "state"), -1))).ToList();
            if (visible.Count == 0)
                continue;
            var best = visible.OrderBy(v => ProgressRules.RecordState(GuardianParser.Number(GuardianParser.At(v, "state"), -1)) switch { "Redeemed" => 0, "Complete; claim reward" => 1, _ => 2 }).First();
            var description = GuardianParser.Text(GuardianParser.At(def, "displayProperties", "description"));
            var detail = new List<string>();
            foreach (var field in new[] { "objectives", "intervalObjectives" })
            {
                var objectives = GuardianParser.At(best, field);
                if (objectives.ValueKind == JsonValueKind.Array)
                foreach (var o in objectives.EnumerateArray())
                    detail.Add(GuardianParser.Text(GuardianParser.At(defs[2], GuardianParser.Text(GuardianParser.At(o, "objectiveHash")), "progressDescription"), "Objective") + $": {GuardianParser.Text(GuardianParser.At(o, "progress"), "?")} / {GuardianParser.Text(GuardianParser.At(o, "completionValue"), "?")}");
            }
            var title = GuardianParser.At(def, "titleInfo", "hasTitle").ValueKind == JsonValueKind.True;
            entries.Add(new(name, title ? "Title / seal record" : "Triumph", ProgressRules.RecordState(GuardianParser.Number(GuardianParser.At(best, "state"), -1)), ProgressRules.Mode(description), description, "Bungie record " + hash, string.Join("\n", detail)));
        }
        var sealRoot = GuardianParser.Text(GuardianParser.At(profile, "profileRecords", "data", "recordSealsRootNodeHash"));
        var sealChildren = GuardianParser.At(defs[3], sealRoot, "children", "presentationNodes");
        if (sealChildren.ValueKind == JsonValueKind.Array)
        foreach (var child in sealChildren.EnumerateArray())
        {
            var sealHash = GuardianParser.Text(GuardianParser.At(child, "presentationNodeHash"));
            var seal = GuardianParser.At(defs[3], sealHash);
            var name = GuardianParser.Text(GuardianParser.At(seal, "displayProperties", "name"));
            if (name == "")
                continue;
            var hashes = new HashSet<string>();
            var visited = new HashSet<string>();
            void Walk(string node)
            {
                if (!visited.Add(node))
                    return;
                var definition = GuardianParser.At(defs[3], node);
                var children = GuardianParser.At(definition, "children", "records");
                if (children.ValueKind == JsonValueKind.Array)
                foreach (var r in children.EnumerateArray())
                    hashes.Add(GuardianParser.Text(GuardianParser.At(r, "recordHash")));
                var nodes = GuardianParser.At(definition, "children", "presentationNodes");
                if (nodes.ValueKind == JsonValueKind.Array)
                foreach (var n in nodes.EnumerateArray())
                    Walk(GuardianParser.Text(GuardianParser.At(n, "presentationNodeHash")));
            }
            Walk(sealHash);
            var visible = hashes.Where(h => records.TryGetValue(h, out var rr) && rr.Any(v => ProgressRules.VisibleRecord(GuardianParser.Number(GuardianParser.At(v, "state"), -1)))).ToList();
            if (visible.Count == 0)
                continue;
            var done = visible.Count(h => records[h].Any(v => (GuardianParser.Number(GuardianParser.At(v, "state"), -1) & 4) == 0));
            var completionHash = GuardianParser.Text(GuardianParser.At(seal, "completionRecordHash"));
            var state = records.TryGetValue(completionHash, out var completion) ? completion.Select(v => GuardianParser.Number(GuardianParser.At(v, "state"), -1)).ToList() : [];
            var status = state.Any(v => v >= 0 && (v & 1) != 0) ? "Redeemed" : state.Any(v => v >= 0 && (v & 4) == 0) ? "Complete; claim reward" : "Incomplete";
            entries.Add(new(name, "Seal", status, "Unclassified", GuardianParser.Text(GuardianParser.At(seal, "displayProperties", "description")), "Bungie seal node " + sealHash, $"{done} / {visible.Count} visible descendant records complete. Hidden records omitted. Title status uses the seal completion record when supplied.\n\n" + string.Join("\n", visible.Select(h => GuardianParser.Text(GuardianParser.At(defs[0], h, "displayProperties", "name"))))));
        }
        foreach (var (hash, states) in collectibles)
        {
            var def = GuardianParser.At(defs[1], hash);
            var name = GuardianParser.Text(GuardianParser.At(def, "displayProperties", "name"));
            var visible = states.Where(s => (s & 6) == 0).ToList();
            if (name == "" || visible.Count == 0)
                continue;
            entries.Add(new(name, "Collectible", visible.Any(s => (s & 1) == 0) ? "Collected" : "Not collected", "Unclassified", GuardianParser.Text(GuardianParser.At(def, "displayProperties", "description")), GuardianParser.Text(GuardianParser.At(def, "sourceString"), "Source not supplied"), "Acquisition source is Bungie's description; current obtainability is not verified."));
        }
        return new(DateTimeOffset.Now, entries, warnings);
    }
    public async Task<List<ProgressEntry>> Vendors(GuardianSnapshot guardian, string characterId)
    {
        var response = await Get($"Destiny2/{guardian.MembershipType}/Profile/{guardian.MembershipId}/Character/{characterId}/Vendors/?components=400,402", true);
        var sales = GuardianParser.At(response, "sales", "data");
        if (sales.ValueKind != JsonValueKind.Object)
            throw new Exception("Vendor sales are unavailable for this character.");
        var manifest = await Get("Destiny2/Manifest/");
        var paths = manifest.GetProperty("jsonWorldComponentContentPaths").GetProperty("en");
        var defs = await Task.WhenAll(Definitions(paths, "DestinyVendorDefinition"), Definitions(paths, "DestinyInventoryItemDefinition"));
        var entries = new List<ProgressEntry>();
        foreach (var vendor in sales.EnumerateObject())
        {
            var name = GuardianParser.Text(GuardianParser.At(defs[0], vendor.Name, "displayProperties", "name"), "Vendor " + vendor.Name);
            var items = GuardianParser.At(vendor.Value, "saleItems");
            if (items.ValueKind != JsonValueKind.Object)
                continue;
            foreach (var item in items.EnumerateObject())
            {
                var hash = GuardianParser.Text(GuardianParser.At(item.Value, "itemHash"));
                var costs = GuardianParser.At(item.Value, "costs");
                var cost = costs.ValueKind == JsonValueKind.Array ? string.Join(", ", costs.EnumerateArray().Select(c => GuardianParser.Text(GuardianParser.At(c, "quantity")) + " " + GuardianParser.Text(GuardianParser.At(defs[1], GuardianParser.Text(GuardianParser.At(c, "itemHash")), "displayProperties", "name"), "currency"))) : "Not supplied";
                var refresh = GuardianParser.Text(GuardianParser.At(response, "vendors", "data", vendor.Name, "nextRefreshDate"), "Not supplied");
                entries.Add(new(GuardianParser.Text(GuardianParser.At(defs[1], hash, "displayProperties", "name"), "Item " + hash), "Vendor offer", GuardianParser.At(response, "vendors", "data", vendor.Name, "enabled").ValueKind == JsonValueKind.False ? "Vendor unavailable" : GuardianParser.Number(GuardianParser.At(item.Value, "saleStatus"), -1) == 0 ? "No sale restriction reported" : "Purchase conditions apply", "Unclassified", GuardianParser.Text(GuardianParser.At(defs[1], hash, "displayProperties", "description")), name, $"Cost: {cost}\nNext refresh: {refresh}\nBungie item: {hash}\nFetched {DateTime.Now:g}. Availability can change.", hash));
            }
        }
        return entries;
    }
}

