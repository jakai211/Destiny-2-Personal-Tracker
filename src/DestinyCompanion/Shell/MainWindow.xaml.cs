using System.Diagnostics;

using System.IO;

using System.Windows;

using System.Windows.Controls;

namespace DestinyCompanion;

public partial class MainWindow : Window
{

    List<Weapon> library = []; List<Weapon> catalog = []; List<Scenario> damage = []; Settings settings = new(); Bungie api = null!; Store store = null!; bool ready, busy; DateTimeOffset? lastSync;

    public MainWindow()
    {
        InitializeComponent();
        settings = Settings.Load();
        api = new(settings);
        store = new(Path.Combine(Settings.Folder, "goals.db"));
        library = Library.Load();
        damage = Library.Damage();
        ApiKey.Password = settings.ApiKey;
        ClientId.Text = settings.ClientId;
        Redirect.Text = settings.Redirect;
        Priority.ItemsSource = new[] { "High", "Medium", "Low" };
        Progress.ItemsSource = new[] { "Planned", "In progress", "Completed" };
        Category.ItemsSource = new[] { "All categories" }.Concat(library.Select(w => w.Category).Distinct().Order());
        Category.SelectedIndex = 0;
        var saved = CollectionCache.Load();
        if (saved != null)
        {
            catalog = saved.Weapons;
            lastSync = saved.SyncedAt;
            Library.Match(library, catalog);
        }
        ready = true;
        Refresh();
        Goals.ItemsSource = store.All();
        DamageGrid.ItemsSource = damage;
        SetupGuardian();
        SetupProgress();
        SetupReference();
        SetupAvailability();
        SetupMissing();
        SetupComparison();
        SetupLocalTools();
        SetupReadableLayout();
        SetupVisualInventory();
        SetupEncyclopedia();
        SetupArmorPlanner();
        SetupModernShell();
        SetupAccounts();
        SetupSources();
        SetupBossIntel();
        SetupInventoryBoard();
        SetupPower();
        SetupAppearance();
        SetupGroupedNavigation();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Tabs.SelectionChanged += (_, e) => { if (e.Source == Tabs && !busy && Tabs.SelectedItem is TabItem tab) Status.Text = tab.Header + " • Saved data until refreshed • Double-click supported rows for full details"; };
        Closed += (_, _) => store.Dispose();
    }

    void Refresh()
    {
        if (!ready)
            return;
        var rows = Library.Filter(library.Concat(Library.Latest(catalog)), Search.Text, Category.SelectedItem?.ToString() ?? "All categories", Speeds.IsChecked == true, Missing.IsChecked == true).Where(w => Owned.IsChecked != true || w.Collection == "Owned").ToList();
        Weapons.ItemsSource = rows;
        RefreshMissing();
        UpdateOverview();
        Status.Text = $"{rows.Count} entries • source tiers, not personalized rankings • availability unverified" + (lastSync.HasValue ? $" • Last sync {lastSync.Value.LocalDateTime:g}" : "");
    }

    void FilterChanged(object sender, RoutedEventArgs e) => Refresh();

    void WeaponSelected(object sender, SelectionChangedEventArgs e)
    {
        if (Weapons.SelectedItem is not Weapon w)
            return;
        WeaponTitle.Text = w.Name;
        WeaponDetail.Text = $"{w.Category}  {w.Element}  •  Source tier: {w.Tier}\n\nCollection: {w.Collection}\nVersion: {w.VersionNote}\nBungie ID: {w.Hash}\nAvailability: {w.Availability}\nSource: {(w.Source == "" ? "Not supplied" : w.Source)}\n\n{w.Notes}\n\n{w.Perks}\n\n{w.Details}\n\n{w.Reference}";
    }

    void AddGoal(object sender, RoutedEventArgs e)
    {
        if (Weapons.SelectedItem is not Weapon w)
            return;
        if (store.All().Any(g => g.Id == w.Id))
        {
            Status.Text = "Already in your goals.";
            return;
        }
        store.Save(new(w.Id, w.Name, "Medium", "Planned", $"Why: {w.Notes}\nSource to verify: {w.Source}\nNext step: verify acquisition route and prerequisites.\nDesired perks: {w.Perks}\nReference: {w.Reference}"));
        Goals.ItemsSource = store.All();
        Status.Text = "Goal saved locally.";
    }

    void GoalSelected(object sender, SelectionChangedEventArgs e)
    {
        if (Goals.SelectedItem is Goal g)
        {
            Priority.SelectedItem = g.Priority;
            Progress.SelectedItem = g.Status;
            GoalNotes.Text = g.Notes;
        }
    }

    void SaveGoal(object sender, RoutedEventArgs e)
    {
        if (Goals.SelectedItem is not Goal g)
            return;
        store.Save(g with
        {
            Priority = Priority.Text,
            Status = Progress.Text,
            Notes = GoalNotes.Text
        });
        Goals.ItemsSource = store.All();
        Status.Text = "Goal updated.";
    }

    void RemoveGoal(object sender, RoutedEventArgs e)
    {
        if (Goals.SelectedItem is not Goal g)
            return;
        store.Remove(g.Id);
        Goals.ItemsSource = store.All();
        GoalNotes.Clear();
    }

    void DamageFilter(object sender, TextChangedEventArgs e)
    {
        if (ready)
            DamageGrid.ItemsSource = damage.Where(s => (s.Name + " " + s.Details).Contains(DamageSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    void DamageSelected(object sender, SelectionChangedEventArgs e)
    {
        if (DamageGrid.SelectedItem is Scenario s)
            DamageDetail.Text = $"{s.Name}\n\n{s.Details}\n\n{s.Reference}\n\nSaved source result; retain all scenario assumptions. Not recalculated for your character.";
    }

    void Persist()
    {
        var changed = settings.ApiKey != ApiKey.Password || settings.ClientId != ClientId.Text.Trim() || settings.Redirect != Redirect.Text.Trim();
        settings.ApiKey = ApiKey.Password.Trim();
        settings.ClientId = ClientId.Text.Trim();
        settings.Redirect = Redirect.Text.Trim();
        if (!Uri.TryCreate(settings.Redirect, UriKind.Absolute, out var u) || u.Scheme != "https" || u.Host != "localhost" || u.AbsolutePath != "/callback")
            throw new Exception("Use an HTTPS localhost /callback address for this first version.");
        if (changed)
        {
            settings.MembershipId = "";
            settings.MembershipType = 0;
            settings.Token = "";
            settings.Expires = default;
            api = new(settings);
            CollectionCache.Clear();
            ResetGuardian();
            catalog.Clear();
            lastSync = null;
            foreach (var w in library)
                w.Collection = "Not synced";
        }
        settings.Save();
    }

    async Task Run(Func<Task> action)
    {
        if (busy)
            return;
        busy = true;
        Tabs.IsEnabled = false;
        Status.Text = "Working…";
        try
        {
            await action();
        }
        catch (Exception ex) { Status.Text = ex is System.Net.Http.HttpRequestException ? "Network request failed. Check your connection and retry." : ex.Message; }
        finally { busy = false; Tabs.IsEnabled = true; }
    }

    async void SaveSettings(object sender, RoutedEventArgs e) => await Run(() => { Persist(); Status.Text = "Settings encrypted and saved for this Windows user."; return Task.CompletedTask; });

    async void TestApi(object sender, RoutedEventArgs e) => await Run(async () => { Persist(); await api.Get("Destiny2/Manifest/"); Status.Text = "Bungie API key accepted. Account sign-in is a separate step."; });

    async Task FetchCatalog()
    {
        var fresh = await api.Catalog();
        foreach (var w in fresh)
        {
            var old = catalog.FirstOrDefault(c => c.Hash == w.Hash);
            if (old != null)
                w.Collection = old.Collection;
        }
        catalog = fresh;
        Library.Match(library, catalog);
        Refresh();
    }

    async void LoadCatalog(object sender, RoutedEventArgs e) => await Run(async () => { Persist(); await FetchCatalog(); Status.Text = $"Loaded {catalog.Count} weapon versions from Bungie. Sign in and sync to check collection status."; });

    async void Connect(object sender, RoutedEventArgs e) => await Run(() => { Persist(); Process.Start(new ProcessStartInfo(api.Begin()) { UseShellExecute = true }); Status.Text = "Finish approval in your browser, then paste the full localhost address below."; return Task.CompletedTask; });

    async void CompleteLogin(object sender, RoutedEventArgs e) => await Run(async () => { var value = Callback.Text; Callback.Clear(); await api.Complete(value); Status.Text = "Connected. You can now sync your collection."; });

    void Disconnect(object sender, RoutedEventArgs e)
    {
        settings.Token = "";
        settings.Expires = default;
        settings.Save();
        api = new(settings);
        CollectionCache.Clear();
        ResetGuardian();
        lastSync = null;
        foreach (var w in library.Concat(catalog))
            w.Collection = "Not synced";
        Refresh();
        Status.Text = "Disconnected. Your local goals remain saved.";
    }

    async void Sync(object sender, RoutedEventArgs e) => await Run(async () => { if (catalog.Count == 0) await FetchCatalog(); var result = await api.Sync(catalog); Library.Match(library, catalog); lastSync = DateTimeOffset.Now; CollectionCache.Save(new(lastSync.Value, catalog)); Refresh(); Status.Text = result; });

}












