using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public record ReferenceEffect(string Name, string Description);
public record IllustratedEntry(string Name, string Category, string Description, string Source, string? IconPath, List<ReferenceEffect>? Effects = null);
public partial class MainWindow
{
    readonly ListBox encyclopediaList = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
    readonly StackPanel encyclopediaDetail = new(); readonly TextBox encyclopediaSearch = new(); readonly ComboBox encyclopediaCategory = new(); readonly TextBlock encyclopediaCount = new() { Foreground = Brushes.Plum };
    List<IllustratedEntry> encyclopedia = [];
    string DefinitionCache => Path.Combine(Settings.Folder, "illustrated-reference.json");
    void SetupEncyclopedia()
    {
        var refs = JsonSerializer.Deserialize<List<ReferenceEntry>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/reference.json"))) ?? [];
        encyclopedia = IconLibrary.All.Where(a => !a.Category.Contains("/old") && !a.Category.Contains("/raw") && !a.Category.Contains("silhouettes")).Select(a =>
        {
            var matches = refs.Where(r => r.Name.Equals(a.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            var recommendations = library.Where(r => !r.Speedrun && r.Name.Equals(a.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            var text = string.Join("\n\n", matches.Select(r => r.Detail + "\nSource: " + r.Source).Concat(recommendations.Select(r => r.Notes + "\n" + r.Perks + "\n" + r.Details + "\nSource: " + r.Reference)));
            return new IllustratedEntry(a.Name, a.Category, text == "" ? "No matching workbook definition. Refresh Bungie definitions to look for game information." : text, "Supplied icon collection / workbook reference", Path.Combine(AppContext.BaseDirectory, "Assets", a.Path));
        }).ToList();
        try
        {
            var definitionFile = File.Exists(DefinitionCache) ? DefinitionCache : Path.Combine(AppContext.BaseDirectory, "Data", "illustrated-definitions.json");
            if (File.Exists(definitionFile))
                encyclopedia.AddRange((JsonSerializer.Deserialize<List<IllustratedEntry>>(File.ReadAllText(definitionFile)) ?? []).Select(e => e with { IconPath = IconLibrary.Find(e.Name, e.Category.Contains("armor", StringComparison.OrdinalIgnoreCase) ? "armor" : e.Category.Contains("weapon", StringComparison.OrdinalIgnoreCase) ? "weapons" : "") }));
        }
        catch { Status.Text = "Saved illustrated definitions could not be read; local assets are available."; }
        var page = Page();
        var top = new StackPanel();
        top.Children.Add(Label("The Archive", 27));
        top.Children.Add(Label("Weapons • armor • perks • origin traits • set bonuses • exotics"));
        var buttons = new WrapPanel();
        buttons.Children.Add(ActionButton("Refresh Bungie definitions", RefreshIllustratedDefinitions));
        top.Children.Add(buttons);
        top.Children.Add(encyclopediaSearch);
        encyclopediaSearch.ToolTip = "Search names, effects and descriptions";
        top.Children.Add(encyclopediaCategory);
        top.Children.Add(encyclopediaCount);
        DockPanel.SetDock(top, Dock.Top);
        page.Children.Add(top);
        var split = new Grid();
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(2, GridUnitType.Star)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(8)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(3, GridUnitType.Star)
        });
        split.Children.Add(encyclopediaList);
        var bar = new GridSplitter { Width = 8, HorizontalAlignment = HorizontalAlignment.Stretch, Background = new SolidColorBrush(Color.FromRgb(90, 60, 110)), ResizeDirection = GridResizeDirection.Columns };
        Grid.SetColumn(bar, 1);
        split.Children.Add(bar);
        var scroll = new ScrollViewer { Content = encyclopediaDetail, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(16, 0, 0, 0) };
        Grid.SetColumn(scroll, 2);
        split.Children.Add(scroll);
        page.Children.Add(split);
        encyclopediaList.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse("""
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Grid Margin="6"><Grid.ColumnDefinitions><ColumnDefinition Width="52"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions><Image Source="{Binding IconPath}" Width="44" Height="44" Stretch="Uniform"/><StackPanel Grid.Column="1"><TextBlock Text="{Binding Name}" Foreground="White" FontSize="15" TextWrapping="Wrap"/><TextBlock Text="{Binding Category}" Foreground="#C7A0D8" TextWrapping="Wrap"/></StackPanel></Grid></DataTemplate>
""");
        ScrollViewer.SetHorizontalScrollBarVisibility(encyclopediaList, ScrollBarVisibility.Disabled);
        var rowStyle = new Style(typeof(ListBoxItem), (Style)FindResource("ModernListItem"));
        rowStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        encyclopediaList.ItemContainerStyle = rowStyle;
        encyclopediaList.SelectionChanged += (_, _) => { encyclopediaDetail.Children.Clear(); if (encyclopediaList.SelectedItem is IllustratedEntry entry) { encyclopediaDetail.Children.Add(InformationCard(entry.Name, entry.Description, entry.IconPath, entry.Category + " • " + entry.Source)); foreach (var effect in entry.Effects ?? []) encyclopediaDetail.Children.Add(InformationCard(effect.Name, effect.Description, IconLibrary.Find(effect.Name), "Initial socket effect")); } };
        encyclopediaList.MouseDoubleClick += (_, _) => { if (encyclopediaList.SelectedItem is IllustratedEntry entry) ShowReadingWindow(entry.Name + "\n\n" + entry.Description + "\n\n" + entry.Source); };
        encyclopediaSearch.TextChanged += (_, _) => FilterEncyclopedia();
        encyclopediaCategory.SelectionChanged += (_, _) => FilterEncyclopedia();
        UpdateEncyclopediaCategories();
        Tabs.Items.Add(new TabItem { Header = "The Archive", Content = page });
    }
    void UpdateEncyclopediaCategories()
    {
        encyclopediaCategory.ItemsSource = new[] { "All categories" }.Concat(encyclopedia.Select(e => e.Category).Distinct().Order());
        encyclopediaCategory.SelectedIndex = 0;
        FilterEncyclopedia();
    }
    void FilterEncyclopedia()
    {
        var entries = encyclopedia.Where(e => encyclopediaCategory.SelectedIndex <= 0 || e.Category == encyclopediaCategory.SelectedItem?.ToString()).Where(e => (e.Name + " " + e.Description).Contains(encyclopediaSearch.Text, StringComparison.OrdinalIgnoreCase)).OrderBy(e => e.Name).ToList();
        encyclopediaList.ItemsSource = entries;
        encyclopediaCount.Text = $"{entries.Count:N0} entries • game definitions and workbook analysis are labeled separately";
    }
    async void RefreshIllustratedDefinitions(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        var manifest = await api.Get("Destiny2/Manifest/");
        var paths = manifest.GetProperty("jsonWorldComponentContentPaths").GetProperty("en");
        var defs = await api.Definitions(paths, "DestinyInventoryItemDefinition");
        var entries = new List<IllustratedEntry>();
        foreach (var property in defs.EnumerateObject())
        {
            var def = property.Value;
            if (GuardianParser.At(def, "redacted").ValueKind == JsonValueKind.True)
                continue;
            var name = GuardianParser.Text(GuardianParser.At(def, "displayProperties", "name"));
            if (name == "")
                continue;
            var type = GuardianParser.Number(GuardianParser.At(def, "itemType"));
            var exotic = GuardianParser.Number(GuardianParser.At(def, "inventory", "tierType")) == 6;
            var icon = IconLibrary.Find(name, type == 2 ? "armor" : type == 3 ? "weapons" : "");
            if (type is not (2 or 3) && icon == null)
                continue;
            var category = type == 2 ? (exotic ? "Exotic armor" : "Armor") : type == 3 ? (exotic ? "Exotic weapons" : "Weapons") : "Perks & effects";
            var description = GuardianParser.Text(GuardianParser.At(def, "displayProperties", "description"));
            var text = new List<string> { GuardianParser.Text(GuardianParser.At(def, "itemTypeDisplayName")), description };
            var effects = new List<ReferenceEffect>();
            var sockets = GuardianParser.At(def, "sockets", "socketEntries");
            if (sockets.ValueKind == JsonValueKind.Array)
            {
                var seen = new HashSet<string>();
                foreach (var socket in sockets.EnumerateArray())
                {
                    var hash = GuardianParser.Text(GuardianParser.At(socket, "singleInitialItemHash"));
                    if (!seen.Add(hash))
                        continue;
                    var plug = GuardianParser.At(defs, hash);
                    var plugName = GuardianParser.Text(GuardianParser.At(plug, "displayProperties", "name"));
                    var plugDescription = GuardianParser.Text(GuardianParser.At(plug, "displayProperties", "description"));
                    if (plugName != "" && plugDescription != "")
                        effects.Add(new(plugName, plugDescription));
                }
            }
            text.Add("Definition ID: " + property.Name + "\nStatic definition and initial socket effects; not a guarantee of a particular random roll.");
            entries.Add(new(name, category, string.Join("\n\n", text.Where(t => t != "")), "Bungie manifest • " + DateTime.Now.ToString("g"), icon, effects));
        }
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(DefinitionCache + ".tmp", JsonSerializer.Serialize(entries));
        File.Move(DefinitionCache + ".tmp", DefinitionCache, true);
        encyclopedia.RemoveAll(e => e.Source.StartsWith("Bungie manifest"));
        encyclopedia.AddRange(entries);
        UpdateEncyclopediaCategories();
        Status.Text = $"Added {entries.Count:N0} Bungie definitions to The Archive.";
    });
}

