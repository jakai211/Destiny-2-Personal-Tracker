using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public record LoadoutDraft(string Name, List<Gear> Items, string Notes);
public partial class MainWindow
{
    List<ProgressEntry> progressEntries = []; readonly DataGrid progressGrid = new(), vendorGrid = new(), loadoutGrid = new(); readonly TextBlock progressDetail = new(), vendorDetail = new(), progressStatus = new(); readonly TextBox progressSearch = new(); readonly ComboBox progressKind = new(), progressState = new(), vendorCharacter = new(), savedLoadouts = new();
    readonly CheckBox soloFilter = new() { Content = "Solo", IsChecked = true, Foreground = Brushes.White, Margin = new Thickness(8) }, coopFilter = new() { Content = "Co-op", IsChecked = true, Foreground = Brushes.White, Margin = new Thickness(8) }, unknownFilter = new() { Content = "Unclassified / mixed", IsChecked = true, Foreground = Brushes.White, Margin = new Thickness(8) };
    readonly TextBox loadoutName = new(), loadoutNotes = new() { Height = 55, AcceptsReturn = true }; List<Gear> draft = [];
    string LoadoutPath => Path.Combine(Settings.Folder, "loadouts.json");
    List<LoadoutDraft> ReadLoadouts()
    {
        try
        {
            return File.Exists(LoadoutPath) ? JsonSerializer.Deserialize<List<LoadoutDraft>>(File.ReadAllText(LoadoutPath)) ?? [] : [];
        }
        catch (JsonException) { return []; }
        catch (IOException) { return []; }
    }
    void SetupProgress()
    {
        var page = Page();
        var head = new StackPanel();
        head.Children.Add(Label("Triumphs, titles & collectibles", 24));
        head.Children.Add(ActionButton("Refresh completion", RefreshProgress));
        head.Children.Add(progressSearch);
        var filters = new WrapPanel();
        progressKind.ItemsSource = new[] { "All", "Triumph", "Title / seal record", "Seal", "Collectible" };
        progressKind.SelectedIndex = 0;
        progressState.ItemsSource = new[] { "All states", "Incomplete / not collected", "Complete / collected" };
        progressState.SelectedIndex = 0;
        filters.Children.Add(progressKind);
        filters.Children.Add(progressState);
        filters.Children.Add(soloFilter);
        filters.Children.Add(coopFilter);
        filters.Children.Add(unknownFilter);
        head.Children.Add(filters);
        head.Children.Add(Label("Solo/co-op labels come from explicit requirement wording. Unclassified does not mean soloable. Both modes are shown by default."));
        progressStatus.Foreground = Brushes.White;
        head.Children.Add(progressStatus);
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        progressDetail.Foreground = Brushes.White;
        progressDetail.TextWrapping = TextWrapping.Wrap;
        var detail = new ScrollViewer { Content = progressDetail, Height = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(detail, Dock.Bottom);
        page.Children.Add(detail);
        Column(progressGrid, "Name", "Name", 380);
        Column(progressGrid, "Type", "Kind", 150);
        Column(progressGrid, "Progress", "Status", 180);
        Column(progressGrid, "Mode", "Mode", 130);
        page.Children.Add(progressGrid);
        Tabs.Items.Add(new TabItem { Header = "Completion", Content = page });
        progressSearch.TextChanged += (_, _) => FilterProgress();
        progressKind.SelectionChanged += (_, _) => FilterProgress();
        progressState.SelectionChanged += (_, _) => FilterProgress();
        foreach (var c in new[] { soloFilter, coopFilter, unknownFilter })
        {
            c.Checked += (_, _) => FilterProgress();
            c.Unchecked += (_, _) => FilterProgress();
        }
        progressGrid.SelectionChanged += (_, _) => { if (progressGrid.SelectedItem is ProgressEntry p) progressDetail.Text = $"{p.Name}\n{p.Description}\n\n{p.Detail}\n\n{p.Source}"; };
        var vendors = Page();
        var vt = new StackPanel();
        vt.Children.Add(Label("Current vendor offers", 24));
        vt.Children.Add(Label("Choose a character. Offers and purchase conditions can differ between characters."));
        vendorCharacter.MinWidth = 180;
        vt.Children.Add(vendorCharacter);
        vt.Children.Add(ActionButton("Refresh offers", RefreshVendors));
        vt.Children.Add(ActionButton("Changes since previous refresh", (_, _) => ShowReadingWindow(vendorChanges)));
        vt.Children.Add(Label("Search offers or vendor names"));
        vt.Children.Add(vendorSearch);
        vt.Children.Add(vendorWeaponsOnly);
        vendorSearch.TextChanged += (_, _) => FilterVendors();
        vendorWeaponsOnly.Checked += (_, _) => FilterVendors();
        vendorWeaponsOnly.Unchecked += (_, _) => FilterVendors();
        DockPanel.SetDock(vt, Dock.Top);
        vendors.Children.Add(vt);
        vendorDetail.Foreground = Brushes.White;
        vendorDetail.TextWrapping = TextWrapping.Wrap;
        var vd = new ScrollViewer { Content = vendorDetail, Height = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(vd, Dock.Bottom);
        vendors.Children.Add(vd);
        Column(vendorGrid, "Item", "Name", 350);
        Column(vendorGrid, "Vendor", "Source", 230);
        Column(vendorGrid, "Conditions", "Status", 230);
        vendors.Children.Add(vendorGrid);
        vendorGrid.SelectionChanged += (_, _) => { if (vendorGrid.SelectedItem is ProgressEntry p) vendorDetail.Text = $"{p.Name}\n{p.Description}\n\n{p.Detail}"; };
        Tabs.Items.Add(new TabItem { Header = "Vendors", Content = vendors });
        var loadouts = Page();
        var lh = new StackPanel();
        lh.Children.Add(Label("Loadout drafts", 24));
        lh.Children.Add(Label("Select gear in Inventory, then add it here. Drafts are local plans; they do not automatically equip gear or optimize stats."));
        lh.Children.Add(Label("Draft name"));
        lh.Children.Add(loadoutName);
        loadoutName.ToolTip = "Loadout name";
        lh.Children.Add(Label("Build notes & intended activity"));
        lh.Children.Add(loadoutNotes);
        loadoutNotes.ToolTip = "Build notes and intended activity";
        var buttons = new WrapPanel();
        buttons.Children.Add(ActionButton("Add selected inventory item", AddDraftItem));
        buttons.Children.Add(ActionButton("Remove selected draft item", RemoveDraftItem));
        buttons.Children.Add(ActionButton("Save draft", SaveDraft));
        buttons.Children.Add(ActionButton("Review slots & stats", ReviewDraft));
        buttons.Children.Add(ActionButton("Update item locations", RefreshDraftItems));
        buttons.Children.Add(ActionButton("New draft", (_, _) => { draft = []; loadoutName.Clear(); loadoutNotes.Clear(); loadoutGrid.ItemsSource = draft; }));
        lh.Children.Add(buttons);
        lh.Children.Add(Label("Open a saved draft"));
        lh.Children.Add(savedLoadouts);
        savedLoadouts.ItemsSource = ReadLoadouts().Select(d => d.Name);
        savedLoadouts.SelectionChanged += (_, _) => { var chosen = ReadLoadouts().FirstOrDefault(d => d.Name == savedLoadouts.SelectedItem?.ToString()); if (chosen != null) { draft = chosen.Items.ToList(); loadoutName.Text = chosen.Name; loadoutNotes.Text = chosen.Notes; loadoutGrid.ItemsSource = draft; } };
        DockPanel.SetDock(lh, Dock.Top);
        loadouts.Children.Add(lh);
        Column(loadoutGrid, "Item", "Name", 300);
        Column(loadoutGrid, "Type", "Kind", 160);
        Column(loadoutGrid, "Last-known location", "Location", 190);
        loadouts.Children.Add(loadoutGrid);
        loadoutGrid.MouseDoubleClick += (_, _) => { if (loadoutGrid.SelectedItem is Gear g) ShowReadingWindow(g.Name + "\n\n" + g.Stats + "\n\n" + g.Perks); };
        Tabs.Items.Add(new TabItem { Header = "Loadouts", Content = loadouts });
        var cached = ScreenCache.Load();
        if (cached != null)
        {
            progressEntries = cached.Entries;
            FilterProgress();
            progressStatus.Text = $"Saved snapshot: {cached.SyncedAt.LocalDateTime:g}. Refresh for current progress.";
        }
        UpdateVendorCharacters();
    }
    void UpdateVendorCharacters()
    {
        vendorCharacter.ItemsSource = guardian?.Characters;
        vendorCharacter.SelectedIndex = guardian?.Characters.Count > 0 ? 0 : -1;
    }
    void FilterProgress()
    {
        progressGrid.ItemsSource = progressEntries.Where(p => progressKind.SelectedIndex == 0 || p.Kind == progressKind.SelectedItem?.ToString()).Where(p => progressState.SelectedIndex == 0 || (progressState.SelectedIndex == 1 ? p.Status is "Incomplete" or "Not collected" : p.Status is "Redeemed" or "Complete; claim reward" or "Collected")).Where(p => p.Mode == "Solo" ? soloFilter.IsChecked == true : p.Mode == "Co-op" ? coopFilter.IsChecked == true : unknownFilter.IsChecked == true).Where(p => (p.Name + " " + p.Description + " " + p.Source).Contains(progressSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    async void RefreshProgress(object sender, RoutedEventArgs e) => await Run(async () => { if (guardian == null) await LoadGuardian(); var snapshot = await api.Progress(guardian!); ScreenCache.Save(snapshot); progressEntries = snapshot.Entries; FilterProgress(); progressStatus.Text = $"{progressEntries.Count} visible entries • refreshed {snapshot.SyncedAt.LocalDateTime:g}\n" + string.Join("\n", snapshot.Warnings); Status.Text = "Completion data refreshed. Hidden and obscured entries are omitted."; });
    async void RefreshVendors(object sender, RoutedEventArgs e) => await Run(async () => { if (guardian == null) { await LoadGuardian(); UpdateVendorCharacters(); } if (vendorCharacter.SelectedItem is not GuardianCharacter c) throw new Exception("Choose a character first."); var offers = await api.Vendors(guardian!, c.Id); currentOffers = offers; FilterVendors(); try { vendorChanges = VendorHistory.Record(c.Id, offers); } catch { vendorChanges = "Could not save vendor history. Existing history was retained; current offers remain available."; } foreach (var weapon in library.Concat(catalog)) { if (weapon.Availability.StartsWith("Vendor offer:")) weapon.Availability = "Unknown"; var offer = offers.FirstOrDefault(o => o.ItemHash == weapon.Hash && o.Status == "No sale restriction reported"); if (offer != null) weapon.Availability = $"Vendor offer: {offer.Source} (checked {DateTime.Now:g}; conditions may apply)"; } Refresh(); Status.Text = $"Offers refreshed for {c.Class} at {DateTime.Now:t}."; });
    void AddDraftItem(object sender, RoutedEventArgs e)
    {
        if (gearGrid.SelectedItem is not Gear g)
        {
            Status.Text = "Select an item in Inventory first.";
            return;
        }
        if (draft.Any(d => d.InstanceId == g.InstanceId))
        {
            Status.Text = "Already in this draft.";
            return;
        }
        draft.Add(g);
        loadoutGrid.ItemsSource = draft.ToList();
    }
    void RemoveDraftItem(object sender, RoutedEventArgs e)
    {
        if (loadoutGrid.SelectedItem is Gear g)
        {
            draft.Remove(g);
            loadoutGrid.ItemsSource = draft.ToList();
        }
    }
    void SaveDraft(object sender, RoutedEventArgs e)
    {
        var name = loadoutName.Text.Trim();
        if (name == "")
        {
            Status.Text = "Enter a loadout name first.";
            return;
        }
        try
        {
            var saved = File.Exists(LoadoutPath) ? JsonSerializer.Deserialize<List<LoadoutDraft>>(File.ReadAllText(LoadoutPath)) ?? throw new JsonException() : new List<LoadoutDraft>();
            saved.RemoveAll(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            saved.Add(new(name, draft.ToList(), loadoutNotes.Text));
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(LoadoutPath + ".tmp", JsonSerializer.Serialize(saved));
            File.Move(LoadoutPath + ".tmp", LoadoutPath, true);
            savedLoadouts.ItemsSource = saved.Select(d => d.Name);
            Status.Text = "Loadout draft saved.";
        }
        catch (JsonException) { Status.Text = "Saved drafts could not be read. The existing file was preserved."; }
        catch (IOException) { Status.Text = "Could not save draft. Check local disk access."; }
    }
}





