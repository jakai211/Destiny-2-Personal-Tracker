using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public static class ArmorPlanner
{
    public static Dictionary<string, int> Stats(Gear gear)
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
    public static List<Gear> Optimize(IEnumerable<Gear> inventory, int classType, string stat)
    {
        var slots = inventory.Where(g => g.ItemType == 2 && g.Bucket != "" && g.InstanceId != "" && (g.ClassType == classType || g.ClassType == 3) && Stats(g).ContainsKey(stat)).GroupBy(g => g.Bucket).OrderBy(g => g.Key).ToList();
        if (slots.Count != 5)
            throw new Exception("Five armor slots with reported values are required. Refresh inventory and choose a stat supplied for all slots.");
        var states = new Dictionary<int, (int Score, List<Gear> Items)> { { 0, (0, []) } };
        foreach (var slot in slots)
        {
            var next = new Dictionary<int, (int Score, List<Gear> Items)>();
            foreach (var state in states)
            foreach (var item in slot)
            {
                var exotics = state.Key + (item.Exotic ? 1 : 0);
                if (exotics > 1)
                    continue;
                var score = state.Value.Score + Stats(item)[stat];
                if (!next.TryGetValue(exotics, out var previous) || score > previous.Score)
                    next[exotics] = (score, state.Value.Items.Append(item).ToList());
            }
            states = next;
        }
        if (states.Count == 0)
            throw new Exception("No complete set fits the one-exotic-armor limit.");
        return states.Values.OrderByDescending(s => s.Score).ThenBy(s => s.Items.Count(g => g.Exotic)).First().Items;
    }
}
public partial class MainWindow
{
    readonly ComboBox buildClass = new() { ItemsSource = new[] { "Hunter", "Titan", "Warlock" }, SelectedIndex = 0 }, buildStat = new(); readonly StackPanel buildResult = new(); List<Gear> plannedArmor = [];
    void SetupArmorPlanner()
    {
        var page = Page();
        var top = new StackPanel();
        top.Children.Add(Label("Armor studio", 28));
        top.Children.Add(Label("Find your highest reported armor-stat total from the items you own. One item per slot, one class, at most one exotic."));
        var controls = new WrapPanel();
        buildClass.Width = 160;
        buildStat.MinWidth = 170;
        controls.Children.Add(buildClass);
        controls.Children.Add(buildStat);
        controls.Children.Add(ActionButton("Find best owned set", PlanArmor));
        controls.Children.Add(ActionButton("Use as loadout draft", UsePlannedArmor));
        top.Children.Add(controls);
        top.Children.Add(Label("Uses the saved inventory snapshot and current item stats. It does not simulate mod changes, subclasses, set bonuses, caps or damage. Items with missing metadata are excluded; nothing is equipped."));
        DockPanel.SetDock(top, Dock.Top);
        page.Children.Add(top);
        page.Children.Add(new ScrollViewer { Content = buildResult, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        buildResult.Children.Add(Label("Refresh Guardian, choose a class and stat, then find a set."));
        Tabs.Items.Add(new TabItem { Header = "Armor studio", Content = page });
        UpdateBuildStats();
    }
    void UpdateBuildStats()
    {
        var selected = buildStat.SelectedItem?.ToString();
        var names = (guardian?.Items ?? []).Where(g => g.ItemType == 2).SelectMany(g => ArmorPlanner.Stats(g).Keys).Distinct().Order().ToList();
        buildStat.ItemsSource = names;
        buildStat.SelectedItem = names.Contains(selected ?? "") ? selected : names.FirstOrDefault();
    }
    void PlanArmor(object sender, RoutedEventArgs e)
    {
        try
        {
            if (guardian == null || buildStat.SelectedItem is not string stat)
                throw new Exception("Refresh Guardian first to load armor and its stats.");
            var type = buildClass.SelectedIndex switch
            {
                0 => 1,
                1 => 0,
                _ => 2
            };
            plannedArmor = ArmorPlanner.Optimize(guardian.Items, type, stat);
            buildResult.Children.Clear();
            buildResult.Children.Add(Label($"{stat}: {plannedArmor.Sum(g => ArmorPlanner.Stats(g).GetValueOrDefault(stat))} reported total", 24));
            buildResult.Children.Add(Label($"Snapshot {guardian.SyncedAt.LocalDateTime:g} • {buildClass.SelectedItem}"));
            foreach (var g in plannedArmor)
                buildResult.Children.Add(InformationCard(g.Name, g.Stats, g.IconPath, g.Kind + " • " + g.Location + (g.Exotic ? " • Exotic" : "")));
        }
        catch (Exception ex) { plannedArmor = []; Status.Text = ex.Message; }
    }
    void UsePlannedArmor(object sender, RoutedEventArgs e)
    {
        if (plannedArmor.Count == 0)
        {
            Status.Text = "Find an armor set first.";
            return;
        }
        draft = plannedArmor.ToList();
        loadoutName.Text = $"{buildClass.SelectedItem} — {buildStat.SelectedItem}";
        loadoutNotes.Text = "Highest reported owned armor total for the selected stat. Subclass and mod changes not simulated.";
        loadoutGrid.ItemsSource = draft;
        NavigateTab("Loadouts");
        Status.Text = "Armor placed in an unsaved draft. Add weapons and save when ready.";
    }
}
