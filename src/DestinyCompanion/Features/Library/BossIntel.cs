using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public static class ReferenceFields
{
    public static Dictionary<string, string> Parse(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? key = null;
        foreach (var line in text.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon > 0)
            {
                key = line[..colon].Trim();
                var value = line[(colon + 1)..].Trim();
                if (result.ContainsKey(key))
                    result[key] += "\n" + value;
                else
                    result[key] = value;
            }
            else if (key != null && !string.IsNullOrWhiteSpace(line))
                result[key] += "\n" + line.Trim();
        }
        return result;
    }
}
public partial class MainWindow
{
    readonly ListBox bossList = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0) }; readonly StackPanel bossBody = new(), damageBody = new(); readonly TextBox bossSearch = new(); readonly ComboBox bossActivity = new(); List<ReferenceEntry> bosses = []; Scenario? pinnedScenario;
    void SetupBossIntel()
    {
        bosses = (JsonSerializer.Deserialize<List<ReferenceEntry>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/reference.json"))) ?? []).Where(r => r.Kind == "Boss Damage / Bosses").ToList();
        var page = Page();
        var header = new StackPanel();
        header.Children.Add(Label("Encounter intelligence", 28));
        header.Children.Add(Label("Boss mechanics, encounter conditions and workbook damage references."));
        header.Children.Add(bossSearch);
        bossActivity.ItemsSource = new[] { "All activities" }.Concat(bosses.Select(b => ReferenceFields.Parse(b.Detail).GetValueOrDefault("Activity", "Unspecified")).Distinct().Order());
        bossActivity.SelectedIndex = 0;
        header.Children.Add(bossActivity);
        DockPanel.SetDock(header, Dock.Top);
        page.Children.Add(header);
        var split = new Grid();
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(240),
            MinWidth = 160
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(8)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        bossList.ItemContainerStyle = (Style)FindResource("ModernListItem");
        bossList.Foreground = Brushes.White;
        bossList.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse("""<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><StackPanel Margin="8"><TextBlock Text="{Binding Name}" Foreground="White" FontSize="15" FontWeight="SemiBold"/><TextBlock Text="{Binding BossSubtitle}" Foreground="#BBA1CA" FontSize="11" TextWrapping="Wrap" Margin="0,5,0,0"/></StackPanel></DataTemplate>""");
        ScrollViewer.SetHorizontalScrollBarVisibility(bossList, ScrollBarVisibility.Disabled);
        split.Children.Add(bossList);
        var divider = new GridSplitter { Width = 8, HorizontalAlignment = HorizontalAlignment.Stretch, ResizeDirection = GridResizeDirection.Columns, Background = new SolidColorBrush(Color.FromArgb(90, 183, 129, 214)) };
        Grid.SetColumn(divider, 1);
        split.Children.Add(divider);
        var scroll = new ScrollViewer { Content = bossBody, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(20, 0, 0, 0) };
        Grid.SetColumn(scroll, 2);
        split.Children.Add(scroll);
        page.Children.Add(split);
        Tabs.Items.Add(new TabItem { Header = "Boss intel", Content = page });
        bossSearch.TextChanged += (_, _) => FilterBosses();
        bossActivity.SelectionChanged += (_, _) => FilterBosses();
        bossList.SelectionChanged += (_, _) => RenderBoss();
        FilterBosses();
        bossList.SelectedIndex = 0;
        if (DamageDetail.Parent is ScrollViewer damageScroll)
        {
            damageScroll.Content = damageBody;
            DamageGrid.SelectionChanged += (_, _) => RenderDamage();
            RenderDamage();
        }
    }
    void FilterBosses()
    {
        bossList.ItemsSource = bosses.Where(b => bossActivity.SelectedIndex <= 0 || ReferenceFields.Parse(b.Detail).GetValueOrDefault("Activity", "Unspecified") == bossActivity.SelectedItem?.ToString()).Where(b => (b.Name + " " + b.Detail).Contains(bossSearch.Text, StringComparison.OrdinalIgnoreCase)).OrderBy(b => b.Name).ToList();
        if (bossList.SelectedItem == null)
        {
            bossBody.Children.Clear();
            bossBody.Children.Add(Label("Select an encounter to open its field report."));
        }
    }
    static Border IntelPanel(string heading, string text, string accent = "#B788D9")
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = heading.ToUpperInvariant(), Foreground = (Brush)new BrushConverter().ConvertFromString(accent)!, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 9) });
        body.Children.Add(new TextBlock { Text = text, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 23 });
        return new Border { Background = new SolidColorBrush(Color.FromArgb(180, 32, 28, 45)), BorderBrush = new SolidColorBrush(Color.FromArgb(100, 127, 87, 159)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(18), Margin = new Thickness(0, 0, 12, 12), Child = body };
    }
    static FrameworkElement IntelHero(string eyebrow, string title, string subtext)
    {
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = eyebrow.ToUpperInvariant(), Foreground = Brushes.Plum, FontSize = 11 });
        text.Children.Add(Label(title, 30));
        text.Children.Add(Label(subtext, 14));
        return new Border { Background = new LinearGradientBrush(Color.FromArgb(190, 58, 32, 77), Color.FromArgb(100, 19, 36, 51), 25), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 162, 112, 185)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 8), Child = text };
    }
    static void IntelMetrics(StackPanel target, Dictionary<string, string> fields, params string[] keys)
    {
        var row = new WrapPanel();
        foreach (var key in keys)
        if (fields.TryGetValue(key, out var value))
        {
            var card = IntelPanel(key, value, "#8CD9DB");
            card.Width = 180;
            row.Children.Add(card);
        }
        target.Children.Add(row);
    }
    void RenderBoss()
    {
        bossBody.Children.Clear();
        if (bossList.SelectedItem is not ReferenceEntry boss)
            return;
        var fields = ReferenceFields.Parse(boss.Detail);
        bossBody.Children.Add(IntelHero(fields.GetValueOrDefault("Activity", "Encounter"), boss.Name, string.Join(" • ", new[] { fields.GetValueOrDefault("Species"), fields.GetValueOrDefault("Model") }.Where(t => !string.IsNullOrWhiteSpace(t)))));
        bossBody.Children.Add(Label("Workbook snapshot • Health and DPS values retain the source’s scale and assumptions; they are not live measurements.", 12));
        IntelMetrics(bossBody, fields, "ingame Health", "effective Health", "Phase", "Range", "Setup");
        foreach (var key in new[] { "Mechanics", "Notes", "Adds", "1 phase Description", "Mods" })
        if (fields.TryGetValue(key, out var value))
            bossBody.Children.Add(IntelPanel(key, value));
        IntelMetrics(bossBody, fields, "clearable DPS", "1 phase DPS");
        var raw = new TextBox { Text = boss.Detail + "\n\n" + boss.Source, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true };
        bossBody.Children.Add(new Expander { Header = "Original values & source", Foreground = Brushes.Plum, Content = raw });
        bossBody.Children.Add(ActionButton("Open full report", (_, _) => ShowReadingWindow(boss.Name + "\n\n" + boss.Detail + "\n\n" + boss.Source)));
    }
    void RenderDamage()
    {
        damageBody.Children.Clear();
        if (DamageGrid.SelectedItem is not Scenario scenario)
        {
            damageBody.Children.Add(IntelHero("Damage laboratory", "Choose a source scenario", "Inspect its conditions, reported damage and multiplier assumptions."));
            return;
        }
        var fields = ReferenceFields.Parse(scenario.Details);
        var name = scenario.Name.Split('\n', 2);
        damageBody.Children.Add(IntelHero(scenario.Mode, name[0], name.Length > 1 ? name[1] : "Source scenario"));
        IntelMetrics(damageBody, fields, "DPS", "Total", "Single", "TtE");
        var multipliers = new WrapPanel();
        foreach (var key in new[] { "Perk", "Surge", "Buff", "Debuff" })
        if (fields.TryGetValue(key, out var value))
        {
            var card = IntelPanel(key + " multiplier", value);
            card.Width = 160;
            multipliers.Children.Add(card);
        }
        damageBody.Children.Add(multipliers);
        damageBody.Children.Add(IntelPanel("Scenario assumptions", scenario.Details));
        var actions = new WrapPanel();
        actions.Children.Add(ActionButton("Pin for comparison", (_, _) => { pinnedScenario = scenario; RenderDamage(); }));
        actions.Children.Add(ActionButton("Clear comparison", (_, _) => { pinnedScenario = null; RenderDamage(); }));
        damageBody.Children.Add(actions);
        if (pinnedScenario != null)
        {
            var previous = ReferenceFields.Parse(pinnedScenario.Details);
            var comparison = new List<string> { "Pinned: " + pinnedScenario.Name, "\nSelected: " + scenario.Name };
            foreach (var key in new[] { "DPS", "Total", "TtE" })
            if (fields.TryGetValue(key, out var a) && previous.TryGetValue(key, out var b))
                comparison.Add($"{key}: {b} → {a}");
            comparison.Add("Different conditions can make these results incomparable. This compares saved workbook values; it does not simulate your loadout.");
            damageBody.Children.Add(IntelPanel("Pinned comparison", string.Join("\n\n", comparison)));
        }
        damageBody.Children.Add(Label(scenario.Reference + " • Saved workbook result; assumptions apply.", 12));
    }
}
