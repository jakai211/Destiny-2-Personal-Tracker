namespace DestinyCompanion;

public static class RollComparison
{
    public static string Compare(Gear gear, IEnumerable<Weapon> recommendations)
    {
        var result = new List<string>();
        foreach (var rec in recommendations.Where(w => !w.Speedrun && w.Name.Equals(gear.Name, StringComparison.OrdinalIgnoreCase) && w.Perks.Contains("Perk 2:")))
        {
            var parts = rec.Perks.Split("Perk 2:", 2);
            var first = parts[0].Replace("Perk 1:", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var second = parts[1].Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var a = first.Intersect(gear.PlugNames, StringComparer.OrdinalIgnoreCase).ToList();
            var b = second.Intersect(gear.PlugNames, StringComparer.OrdinalIgnoreCase).ToList();
            result.Add($"{rec.Reference}\nColumn 1 matches: {(a.Count > 0 ? string.Join(", ", a) : "none in selected plugs")}\nColumn 2 matches: {(b.Count > 0 ? string.Join(", ", b) : "none in selected plugs")}\nRecommended: {string.Join(" / ", first)} + {string.Join(" / ", second)}");
        }
        return result.Count == 0 ? "No matching spreadsheet roll recommendation." : string.Join("\n\n", result) + "\n\nName-based comparison of inserted plugs, including inactive plugs. Unselected alternate perks are not checked. Perk pairing and version compatibility are not validated.";
    }

    public static string Alternates(Gear gear, IEnumerable<Weapon> recommendations)
    {
        if (gear.SocketOptions.Count == 0)
            return "Refresh inventory to inspect API-reported alternate socket options.";
        var lines = new List<string>();
        foreach (var rec in recommendations.Where(w => !w.Speedrun && w.Name.Equals(gear.Name, StringComparison.OrdinalIgnoreCase) && w.Perks.Contains("Perk 2:")))
        {
            var parts = rec.Perks.Split("Perk 2:", 2);
            var first = parts[0].Replace("Perk 1:", "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var second = parts[1].Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var usable = gear.SocketOptions.Where(o => o.Inserted || o.CanInsert).ToList();
            var pairs = (from a in usable where first.Contains(a.Name, StringComparer.OrdinalIgnoreCase) from b in usable where second.Contains(b.Name, StringComparer.OrdinalIgnoreCase) && a.Socket != b.Socket select a.Name + " + " + b.Name).Distinct().ToList();
            lines.Add(rec.Reference + "\n" + (pairs.Count > 0 ? "Matches across distinct reported sockets: " + string.Join("; ", pairs) : "No pair found across the reported usable sockets."));
        }
        return string.Join("\n\n", lines) + "\nOnly per-item options returned by Bungie are checked. Shared plug sets, crafting unlocks and cross-socket restrictions are not fully modeled; matches are candidates, not guaranteed active rolls.";
    }
}
