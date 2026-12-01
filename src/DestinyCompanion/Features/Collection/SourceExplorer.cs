using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public record AcquisitionSource(string Name, int Missing, int Recommended, int VendorOffers, List<AcquisitionRow> Weapons);
public static class SourceExplorer
{
    public static List<AcquisitionSource> Group(IEnumerable<AcquisitionRow> rows) => rows.Where(w => w.Collection == "Not collected").GroupBy(w => string.IsNullOrWhiteSpace(w.Source) ? "Source not supplied" : w.Source.Trim()).Select(g => new AcquisitionSource(g.Key, g.Count(), g.Count(w => w.Tier is "S" or "A"), g.Count(w => w.Availability == "Vendor offer"), g.OrderBy(w => w.Name).ToList())).OrderByDescending(s => s.VendorOffers).ThenByDescending(s => s.Recommended).ThenBy(s => s.Name).ToList();
}
public partial class MainWindow
{
    readonly DataGrid sourceGrid = new(); readonly TextBox sourceSearch = new(); readonly StackPanel sourceDetail = new(); readonly CheckBox sourceOpportunities = new() { Content = "With observed vendor offers", Foreground = Brushes.White, Margin = new Thickness(8) }; readonly TextBlock sourceSummary = new() { Foreground = Brushes.Plum }; bool sourcesReady;
    void SetupSources()
    {
        var page = Page();
        var head = new StackPanel();
        head.Children.Add(Label("Acquisition sources", 27));
        head.Children.Add(Label("Explore your uncollected weapons by reported source. Refresh collection and vendor offers to update the evidence."));
        head.Children.Add(sourceSearch);
        head.Children.Add(sourceOpportunities);
        head.Children.Add(sourceSummary);
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        Column(sourceGrid, "Source", "Name", 380);
        Column(sourceGrid, "Missing", "Missing", 80);
        Column(sourceGrid, "Source S/A tiers", "Recommended", 110);
        Column(sourceGrid, "Vendor offers", "VendorOffers", 100);
        var split = new Grid();
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(8)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        split.Children.Add(sourceGrid);
        var bar = new GridSplitter { Width = 8, HorizontalAlignment = HorizontalAlignment.Stretch, ResizeDirection = GridResizeDirection.Columns, Background = new SolidColorBrush(Color.FromArgb(110, 169, 114, 193)) };
        Grid.SetColumn(bar, 1);
        split.Children.Add(bar);
        var details = new ScrollViewer { Content = sourceDetail, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(16, 0, 0, 0) };
        Grid.SetColumn(details, 2);
        split.Children.Add(details);
        page.Children.Add(split);
        Tabs.Items.Add(new TabItem { Header = "Sources", Content = page });
        sourceSearch.TextChanged += (_, _) => RefreshSources();
        sourceOpportunities.Checked += (_, _) => RefreshSources();
        sourceOpportunities.Unchecked += (_, _) => RefreshSources();
        sourceGrid.SelectionChanged += (_, _) => RenderSource();
        sourceGrid.MouseDoubleClick += (_, _) => { if (sourceGrid.SelectedItem is AcquisitionSource source) ShowReadingWindow(source.Name + "\n\n" + string.Join("\n\n", source.Weapons.Select(w => w.Name + "\n" + w.Availability + "\n" + w.Evidence))); };
        sourcesReady = true;
        RefreshSources();
    }
    void RefreshSources()
    {
        if (!sourcesReady)
            return;
        var selected = (sourceGrid.SelectedItem as AcquisitionSource)?.Name;
        var sources = SourceExplorer.Group(acquisitionRows).Where(s => sourceOpportunities.IsChecked != true || s.VendorOffers > 0).Where(s => (s.Name + " " + string.Join(" ", s.Weapons.Select(w => w.Name))).Contains(sourceSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
        sourceGrid.ItemsSource = sources;
        sourceGrid.SelectedItem = sources.FirstOrDefault(s => s.Name == selected);
        sourceSummary.Text = $"{sources.Count} sources • {sources.Sum(s => s.Missing)} uncollected weapon versions. S/A tiers are source-category rankings, not a global score.";
        if (sourceGrid.SelectedItem == null)
        {
            sourceDetail.Children.Clear();
            sourceDetail.Children.Add(Label(catalog.Count == 0 ? "Sync your collection to browse acquisition sources." : "Choose a source to see its weapons and evidence."));
        }
    }
    void RenderSource()
    {
        sourceDetail.Children.Clear();
        if (sourceGrid.SelectedItem is not AcquisitionSource source)
            return;
        sourceDetail.Children.Add(Label(source.Name, 22));
        sourceDetail.Children.Add(Label("Source text is historical guidance. It does not prove an activity is available now or guarantee a drop. Separate source descriptions are kept intact."));
        foreach (var weapon in source.Weapons)
        {
            sourceDetail.Children.Add(InformationCard(weapon.Name, $"{weapon.Category} • source tier {weapon.Tier}\n\n{weapon.Evidence}\n\n{weapon.Version}", IconLibrary.Find(weapon.Name, "weapons"), weapon.Availability));
            foreach (var offer in currentOffers.Where(o => o.ItemHash == weapon.Hash))
                sourceDetail.Children.Add(InformationCard(offer.Source, offer.Detail, null, offer.Status));
        }
    }
}
