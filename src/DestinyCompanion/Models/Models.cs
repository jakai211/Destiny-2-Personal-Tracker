using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
namespace DestinyCompanion;

public class Weapon
{
    public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Category { get; set; } = "";
    public string Element { get; set; } = ""; public string Tier { get; set; } = ""; public string Source { get; set; } = "";
    public string Notes { get; set; } = ""; public string Perks { get; set; } = ""; public string Details { get; set; } = "";
    public string Reference { get; set; } = ""; public bool Speedrun
    {
        get; set;
    }
    public string Collection { get; set; } = "Not synced"; public string Availability { get; set; } = "Unknown";
    public string Hash { get; set; } = ""; public string Collectible { get; set; } = "";
    public int Season
    {
        get; set;
    }
    public int ManifestIndex
    {
        get; set;
    }
    public string VersionNote { get; set; } = "";
}
public record Scenario(string Name, string Mode, string Details, string Reference);
public record Goal(string Id, string Name, string Priority, string Status, string Notes);
public static class Library
{
    public static List<Weapon> Latest(IEnumerable<Weapon> items) => items.GroupBy(w => w.Name, StringComparer.OrdinalIgnoreCase).Select(g =>
    {
        var candidates = g.ToList();
        var usable = candidates.Where(w => w.Collectible != "").ToList();
        if (usable.Count > 0)
            candidates = usable;
        var selected = candidates.Any(w => w.Season == 0) ? candidates.OrderByDescending(w => w.ManifestIndex).ThenBy(w => w.Hash, StringComparer.Ordinal).First() : candidates.OrderByDescending(w => w.Season).ThenByDescending(w => w.ManifestIndex).ThenBy(w => w.Hash, StringComparer.Ordinal).First();
        var certain = selected.Season > 0 && candidates.All(w => w.Season > 0) && candidates.Count(w => w.Season == selected.Season) == 1;
        selected.VersionNote = g.Count() == 1 ? "Only catalog version" : certain ? $"Newest release: season {selected.Season}" : $"Latest-version estimate: {(selected.Season > 0 ? $"season {selected.Season}, " : "")}manifest order used where release dates tie or are missing";
        return selected;
    }).ToList();
    public static void Match(IEnumerable<Weapon> recommendations, IEnumerable<Weapon> catalog)
    {
        var lookup = Latest(catalog).ToDictionary(w => w.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var w in recommendations)
        {
            if (lookup.TryGetValue(w.Name, out var target))
            {
                w.Hash = target.Hash;
                w.Collectible = target.Collectible;
                w.Collection = target.Collection;
                w.Season = target.Season;
                w.VersionNote = target.VersionNote;
            }
            else
            {
                w.Collection = "Unmapped";
                w.VersionNote = "No exact name match in the current catalog";
            }
        }
    }
    public static List<Weapon> Load() => JsonSerializer.Deserialize<List<Weapon>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/weapons.json")))!;
    public static List<Scenario> Damage() => JsonSerializer.Deserialize<List<Scenario>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/scenarios.json")))!;
    public static IEnumerable<Weapon> Filter(IEnumerable<Weapon> data, string query, string category, bool speeds, bool missing) => data.Where(w => (speeds || !w.Speedrun) && (category == "All categories" || w.Category == category) && (!missing || w.Collection == "Not collected") && ($"{w.Name} {w.Perks} {w.Source} {w.Notes}".Contains(query, StringComparison.OrdinalIgnoreCase)));
    public static string CollectionStatus(IEnumerable<int> states, bool owned)
    {
        if (owned)
            return "Owned";
        var visible = states.Where(s => (s & 6) == 0).ToList();
        return visible.Count == 0 ? "Unknown" : visible.Any(s => (s & 1) == 0) ? "Collected; not owned" : "Not collected";
    }
}
public sealed class Store : IDisposable
{
    readonly SqliteConnection db;
    public Store(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        db = new($"Data Source={path}");
        db.Open();
        using var c = db.CreateCommand();
        c.CommandText = "CREATE TABLE IF NOT EXISTS goals(id TEXT PRIMARY KEY,name TEXT,priority TEXT,status TEXT,notes TEXT)";
        c.ExecuteNonQuery();
    }
    public void Save(Goal g)
    {
        using var c = db.CreateCommand();
        c.CommandText = "INSERT INTO goals VALUES($i,$n,$p,$s,$t) ON CONFLICT(id) DO UPDATE SET priority=$p,status=$s,notes=$t";
        c.Parameters.AddWithValue("$i", g.Id);
        c.Parameters.AddWithValue("$n", g.Name);
        c.Parameters.AddWithValue("$p", g.Priority);
        c.Parameters.AddWithValue("$s", g.Status);
        c.Parameters.AddWithValue("$t", g.Notes);
        c.ExecuteNonQuery();
    }
    public List<Goal> All()
    {
        using var c = db.CreateCommand();
        c.CommandText = "SELECT * FROM goals ORDER BY CASE priority WHEN 'High' THEN 0 WHEN 'Medium' THEN 1 ELSE 2 END,name";
        using var r = c.ExecuteReader();
        var a = new List<Goal>();
        while (r.Read())
            a.Add(new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4)));
        return a;
    }
    public void Remove(string id)
    {
        using var c = db.CreateCommand();
        c.CommandText = "DELETE FROM goals WHERE id=$i";
        c.Parameters.AddWithValue("$i", id);
        c.ExecuteNonQuery();
    }
    public void Dispose() => db.Dispose();
}
