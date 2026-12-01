using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public partial class MainWindow
{
    Gear? comparisonBase;
    readonly TextBlock comparisonText = new() { Text = "Pin an inventory item, then select another to compare their reported stats.", TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.White };
    void SetupComparison()
    {
        if (gearDetail.Parent is not StackPanel panel)
            return;
        panel.Children.Add(Label("Compare owned gear", 18));
        panel.Children.Add(ActionButton("Pin selected item", (_, _) => { if (gearGrid.SelectedItem is Gear g) { comparisonBase = g; RenderComparison(); } }));
        panel.Children.Add(ActionButton("Clear comparison", (_, _) => { comparisonBase = null; RenderComparison(); }));
        panel.Children.Add(comparisonText);
        gearGrid.SelectionChanged += (_, _) => RenderComparison();
    }
    static Dictionary<string, int> ReportedStats(Gear gear)
    {
        var result = new Dictionary<string, int>();
        foreach (var line in gear.Stats.Split('\n'))
        {
            var colon = line.LastIndexOf(':');
            if (colon > 0 && int.TryParse(line[(colon + 1)..].Trim(), out var value))
                result[line[..colon].Trim()] = value;
        }
        return result;
    }
    void RenderComparison()
    {
        if (comparisonBase == null)
        {
            comparisonText.Text = "Pin an inventory item, then select another to compare their reported stats.";
            return;
        }
        if (gearGrid.SelectedItem is not Gear selected)
        {
            comparisonText.Text = "Pinned: " + comparisonBase.Name;
            return;
        }
        var left = ReportedStats(comparisonBase);
        var right = ReportedStats(selected);
        var lines = new List<string> { $"Pinned: {comparisonBase.Name} ({comparisonBase.Location})", $"Selected: {selected.Name} ({selected.Location})", "", "Reported stats: pinned → selected (difference)" };
        foreach (var name in left.Keys.Union(right.Keys).Order())
        {
            var hasLeft = left.TryGetValue(name, out var a);
            var hasRight = right.TryGetValue(name, out var b);
            lines.Add($"{name}: {(hasLeft ? a.ToString() : "—")} → {(hasRight ? b.ToString() : "—")}" + (hasLeft && hasRight ? $" ({b - a:+0;-0;0})" : ""));
        }
        lines.Add("\nStats are API values, not simulated damage. Different weapon archetypes may not be directly comparable.");
        var added = selected.PlugNames.Except(comparisonBase.PlugNames, StringComparer.OrdinalIgnoreCase);
        var removed = comparisonBase.PlugNames.Except(selected.PlugNames, StringComparer.OrdinalIgnoreCase);
        lines.Add("\nOnly on selected: " + string.Join(", ", added));
        lines.Add("Only on pinned: " + string.Join(", ", removed));
        comparisonText.Text = string.Join("\n", lines);
    }
    readonly TextBox vendorSearch = new(); readonly CheckBox vendorWeaponsOnly = new() { Content = "Weapons only", Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(8) }; List<ProgressEntry> currentOffers = [];
    void FilterVendors()
    {
        var hashes = catalog.Select(w => w.Hash).ToHashSet();
        vendorGrid.ItemsSource = currentOffers.Where(o => vendorWeaponsOnly.IsChecked != true || hashes.Contains(o.ItemHash)).Where(o => $"{o.Name} {o.Source} {o.Description}".Contains(vendorSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    void RefreshDraftItems(object sender, RoutedEventArgs e)
    {
        if (guardian == null)
        {
            Status.Text = "Refresh Guardian first to update draft locations.";
            return;
        }
        var items = guardian.Items.Where(g => g.InstanceId != "").GroupBy(g => g.InstanceId).ToDictionary(g => g.Key, g => g.First());
        var missing = 0;
        draft = draft.Select(g => { if (items.TryGetValue(g.InstanceId, out var current)) return current; missing++; return g; }).ToList();
        loadoutGrid.ItemsSource = draft;
        Status.Text = $"Draft updated from the inventory snapshot. {missing} items absent from that snapshot retain their saved details. Save draft to keep changes.";
    }
}
