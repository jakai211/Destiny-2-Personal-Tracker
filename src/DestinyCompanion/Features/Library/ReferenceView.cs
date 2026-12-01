using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public record ReferenceEntry(string Name, string Kind, string Detail, string Source)
{
    public string BossSubtitle => ReferenceFields.Parse(Detail).GetValueOrDefault("Activity", "Encounter") + " • " + Source.Split('/').Last().Trim();
}
public partial class MainWindow
{
    void SetupReference()
    {
        var data = JsonSerializer.Deserialize<List<ReferenceEntry>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/reference.json"))) ?? [];
        var page = Page();
        var top = new StackPanel();
        top.Children.Add(Label("Stats & mechanics reference", 24));
        top.Children.Add(Label("Workbook measurements and explanations. Source assumptions apply; values are not live calculations for your loadout."));
        var query = new TextBox();
        var category = new ComboBox { ItemsSource = new[] { "All references" }.Concat(data.Select(d => d.Kind).Distinct()), SelectedIndex = 0 };
        top.Children.Add(query);
        top.Children.Add(category);
        DockPanel.SetDock(top, Dock.Top);
        page.Children.Add(top);
        var grid = new DataGrid();
        Column(grid, "Entry", "Name", 330);
        Column(grid, "Source section", "Kind", 320);
        var detail = new TextBlock { Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(15, 0, 0, 0) };
        var split = new Grid();
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(3, GridUnitType.Star)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(2, GridUnitType.Star)
        });
        split.Children.Add(grid);
        var designedDetail = new StackPanel { Margin = new Thickness(15, 0, 0, 0) };
        var scroll = new ScrollViewer { Content = designedDetail, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetColumn(scroll, 1);
        split.Children.Add(scroll);
        page.Children.Add(split);
        void Filter()
        {
            grid.ItemsSource = data.Where(r => (category.SelectedIndex == 0 || r.Kind == category.SelectedItem?.ToString()) && (r.Name + " " + r.Detail).Contains(query.Text, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        query.TextChanged += (_, _) => Filter();
        category.SelectionChanged += (_, _) => Filter();
        grid.SelectionChanged += (_, _) => { if (grid.SelectedItem is ReferenceEntry r) { detail.Text = r.Name + "\n\n" + r.Detail + "\n\n" + r.Source; RenderReferenceCards(designedDetail, r); } };
        AddLargeDetail(grid, detail);
        Filter();
        Tabs.Items.Add(new TabItem { Header = "Reference", Content = page });
    }
    void RenderReferenceCards(StackPanel target, ReferenceEntry entry)
    {
        target.Children.Clear();
        target.Children.Add(IntelHero(entry.Kind, entry.Name, "Workbook reference • source assumptions apply"));
        var fields = ReferenceFields.Parse(entry.Detail);
        if (fields.Count == 0)
            target.Children.Add(IntelPanel("Source notes", entry.Detail));
        else
        foreach (var field in fields)
            target.Children.Add(IntelPanel(field.Key, field.Value));
        if (entry.Kind == "Boss Damage / Bosses")
            target.Children.Add(ActionButton("Open encounter report", (_, _) => { bossActivity.SelectedIndex = 0; bossSearch.Clear(); bossList.SelectedItem = bosses.FirstOrDefault(b => b.Source == entry.Source); NavigateTab("Boss intel"); }));
        target.Children.Add(Label(entry.Source, 12));
        target.Children.Add(ActionButton("Read original source values", (_, _) => ShowReadingWindow(entry.Name + "\n\n" + entry.Detail + "\n\n" + entry.Source)));
    }
}

