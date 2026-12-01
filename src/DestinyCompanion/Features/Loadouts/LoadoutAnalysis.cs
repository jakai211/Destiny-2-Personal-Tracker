using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public static class LoadoutAnalysis
{
    public static string Describe(IEnumerable<Gear> source)
    {
        var items = source.ToList();
        if (items.Count == 0)
            return "Add inventory gear to a draft to review its slots and reported armor stats.";
        var lines = new List<string>();
        foreach (var group in items.Where(i => i.Bucket != "").GroupBy(i => i.Bucket).Where(g => g.Count() > 1))
            lines.Add("Slot conflict: " + string.Join(", ", group.Select(i => i.Name)));
        foreach (var type in new[] { 2, 3 })
        if (items.Count(i => i.ItemType == type && i.Exotic) > 1)
            lines.Add("Exotic limit: more than one exotic " + (type == 2 ? "armor piece" : "weapon") + " in this draft.");
        var classes = items.Where(i => i.ItemType == 2 && i.ClassType is >= 0 and <= 2).Select(i => i.ClassType).Distinct().ToList();
        if (classes.Count > 1)
            lines.Add("Class conflict: armor from multiple classes.");
        if (items.Any(i => i.Bucket == ""))
            lines.Add("Some items lack slot metadata. Refresh inventory, then update draft items to check them.");
        if (lines.Count == 0)
            lines.Add("No duplicate slot, armor-class or exotic-count conflict found in the available metadata.");
        lines.Add("\nReported armor stat totals");
        var totals = new Dictionary<string, int>();
        foreach (var gear in items.Where(i => i.ItemType == 2))
        foreach (var line in gear.Stats.Split('\n'))
        {
            var colon = line.LastIndexOf(':');
            if (colon > 0 && int.TryParse(line[(colon + 1)..].Trim(), out var value))
            {
                var name = line[..colon].Trim();
                totals[name] = totals.GetValueOrDefault(name) + value;
            }
        }
        lines.Add(totals.Count == 0 ? "No armor stat values supplied." : string.Join("\n", totals.OrderBy(p => p.Key).Select(p => $"{p.Key}: {p.Value}")));
        lines.Add("\nThese are sums of item-reported values, not final character stats. Subclass effects, conditional bonuses, caps and build interactions are not simulated. A conflict-free draft is not a guarantee that every item can currently be equipped.");
        return string.Join("\n", lines);
    }
}
public partial class MainWindow
{
    readonly TextBlock draftAnalysis = new() { Foreground = System.Windows.Media.Brushes.White, TextWrapping = TextWrapping.Wrap };
    void ReviewDraft(object sender, RoutedEventArgs e) => ShowReadingWindow(LoadoutAnalysis.Describe(draft));
    void ShowDraftItem(object sender, SelectionChangedEventArgs e)
    {
        if (loadoutGrid.SelectedItem is Gear g)
            ShowDraftDescription(g);
    }
    void ShowDraftDescription(Gear g)
    {
        draftAnalysis.Text = $"{g.Name}\n{g.Kind} • {g.Location}\n\n{g.Stats}\n\n{g.Perks}";
    }
}
