using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public record AcquisitionRow(string Hash, string Name, string Category, string Collection, string Tier, string Source, string Availability, string Evidence, string Recommendation, string Version);
public partial class MainWindow
{
    readonly DataGrid missingGrid = new();
    readonly TextBox missingSearch = new();
    readonly TextBlock missingSummary = new(), missingDetail = new();
    readonly ComboBox missingState = new(), missingAvailability = new(), missingOrder = new();
    List<AcquisitionRow> acquisitionRows = [];
    bool missingReady;
    void SetupMissing()
    {
        var page = Page();
        var head = new StackPanel();
        head.Children.Add(Label("Missing weapons", 25));
        head.Children.Add(Label("One newest version per weapon name. Source tiers compare weapons within their workbook category; they are not personalized scores."));
        var actions = new WrapPanel();
        actions.Children.Add(ActionButton("Sync collection", Sync));
        actions.Children.Add(ActionButton("Export this list", ExportMissing));
        head.Children.Add(actions);
        head.Children.Add(Label("Search weapon, source, category or recommendation"));
        head.Children.Add(missingSearch);
        var filters = new WrapPanel();
        missingState.ItemsSource = new[] { "Never collected", "Collected but not owned", "Both missing groups", "Unknown collection" };
        missingState.SelectedIndex = 0;
        missingAvailability.ItemsSource = new[] { "All availability", "Vendor offer", "Obtainable", "Rotation dependent", "Currently unobtainable", "Unknown" };
        missingAvailability.SelectedIndex = 0;
        missingOrder.ItemsSource = new[] { "Weapon name", "Source / activity", "Source tier within category", "Vendor offers first" };
        missingOrder.SelectedIndex = 0;
        filters.Children.Add(missingState);
        filters.Children.Add(missingAvailability);
        filters.Children.Add(missingOrder);
        head.Children.Add(filters);
        missingSummary.Foreground = System.Windows.Media.Brushes.LightSteelBlue;
        head.Children.Add(missingSummary);
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        missingDetail.Text = "Choose a weapon to see its source, recommendation and availability evidence.";
        missingDetail.Foreground = System.Windows.Media.Brushes.White;
        missingDetail.TextWrapping = TextWrapping.Wrap;
        var detail = new ScrollViewer { Content = missingDetail, Height = 175, Margin = new Thickness(0, 12, 0, 0), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(detail, Dock.Bottom);
        page.Children.Add(detail);
        Column(missingGrid, "Weapon", "Name", 225);
        Column(missingGrid, "Category", "Category", 120);
        Column(missingGrid, "Tier", "Tier", 55);
        Column(missingGrid, "Source / activity", "Source", 260);
        Column(missingGrid, "Availability", "Availability", 185);
        page.Children.Add(missingGrid);
        Tabs.Items.Insert(3, new TabItem { Header = "Missing weapons", Content = page });
        missingGrid.SelectionChanged += (_, _) => { if (missingGrid.SelectedItem is AcquisitionRow row) missingDetail.Text = $"{row.Name} • {row.Collection}\n{row.Version}\n\nSource: {row.Source}\nAvailability: {row.Availability}\n{row.Evidence}\n\n{row.Recommendation}"; };
        missingSearch.TextChanged += (_, _) => FilterMissing();
        foreach (var filter in new[] { missingState, missingAvailability, missingOrder })
            filter.SelectionChanged += (_, _) => FilterMissing();
        missingReady = true;
        RefreshMissing();
    }
    void RefreshMissing()
    {
        if (!missingReady)
            return;
        Dictionary<string, AvailabilityEvidence> evidence;
        try
        {
            evidence = AvailabilityStore.Load();
        }
        catch { evidence = []; }
        var recommendations = library.Where(w => !w.Speedrun && w.Hash != "").GroupBy(w => w.Hash).ToDictionary(g => g.Key, g => g.ToList());
        acquisitionRows = Library.Latest(catalog).Select(w =>
        {
            var sources = recommendations.GetValueOrDefault(w.Hash) ?? [];
            var best = sources.OrderBy(s => TierOrder(s.Tier)).FirstOrDefault();
            var note = evidence.GetValueOrDefault(w.Hash);
            var vendor = w.Availability.StartsWith("Vendor offer:");
            var availability = note?.Status ?? (vendor ? "Vendor offer" : "Unknown");
            var detail = note != null ? $"Saved verification: {note.CheckedAt.LocalDateTime:g}\n{note.Evidence}" : vendor ? w.Availability : "No verified current acquisition status. Source text alone does not prove obtainability.";
            return new AcquisitionRow(w.Hash, w.Name, best?.Category ?? w.Category, w.Collection, best?.Tier ?? "—", string.IsNullOrWhiteSpace(w.Source) ? best?.Source ?? "Not supplied" : w.Source, availability, detail, string.Join("\n\n", sources.Select(s => $"{s.Category} • tier {s.Tier}\n{s.Notes}\n{s.Perks}\n{s.Reference}")), w.VersionNote);
        }).ToList();
        FilterMissing();
        RefreshSources();
    }
    static int TierOrder(string tier) => tier.Trim().ToUpperInvariant() switch { "S" => 0, "A" => 1, "B" => 2, "C" => 3, "D" => 4, "F" => 5, _ => 6 };
    void FilterMissing()
    {
        if (!missingReady)
            return;
        var rows = acquisitionRows.Where(w => missingState.SelectedIndex switch { 0 => w.Collection == "Not collected", 1 => w.Collection == "Collected; not owned", 2 => w.Collection is "Not collected" or "Collected; not owned", _ => w.Collection is "Unknown" or "Not synced" or "Unmapped" }).Where(w => missingAvailability.SelectedIndex == 0 || w.Availability == missingAvailability.SelectedItem?.ToString()).Where(w => $"{w.Name} {w.Source} {w.Category} {w.Recommendation}".Contains(missingSearch.Text, StringComparison.OrdinalIgnoreCase));
        rows = missingOrder.SelectedIndex switch
        {
            1 => rows.OrderBy(w => w.Source).ThenBy(w => w.Name),
            2 => rows.OrderBy(w => w.Category).ThenBy(w => TierOrder(w.Tier)).ThenBy(w => w.Name),
            3 => rows.OrderBy(w => w.Availability == "Vendor offer" ? 0 : 1).ThenBy(w => w.Name),
            _ => rows.OrderBy(w => w.Name)
        };
        var shown = rows.ToList();
        missingGrid.ItemsSource = shown;
        missingSummary.Text = catalog.Count == 0 ? "Sync your collection to populate this list." : $"{shown.Count} weapons shown • {acquisitionRows.Count} newest catalog entries • " + (lastSync.HasValue ? $"Collection snapshot {lastSync.Value.LocalDateTime:g}" : "Collection not synced");
    }
    void ExportMissing(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Export displayed missing weapons", Filter = "CSV files (*.csv)|*.csv", FileName = "Destiny-missing-weapons.csv" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            static string Cell(string text)
            {
                if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
                    text = "'" + text;
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            var lines = new List<string> { "Weapon,Category,Collection,Tier,Source,Availability,Evidence,Version" };
            foreach (var row in missingGrid.Items.Cast<AcquisitionRow>())
                lines.Add(string.Join(",", new[] { row.Name, row.Category, row.Collection, row.Tier, row.Source, row.Availability, row.Evidence, row.Version }.Select(Cell)));
            File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true));
            Status.Text = "Displayed weapon list exported.";
        }
        catch (IOException) { Status.Text = "Could not export. Close the destination file and try again."; }
    }
}

