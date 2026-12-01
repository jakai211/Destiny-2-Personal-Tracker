using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public partial class MainWindow
{
    GuardianSnapshot? guardian;
    readonly DataGrid characterGrid = new(), gearGrid = new(), questGrid = new();
    readonly TextBlock guardianSummary = new(), gearDetail = new(), questDetail = new();
    readonly TextBox gearSearch = new(), questSearch = new();
    readonly ComboBox gearLocation = new(), gearKind = new(), transferTarget = new();
    readonly StackPanel gearActions = new() { Orientation = Orientation.Horizontal };
    bool actionsNeedRefresh = true;
    internal void PreviewGuardian(GuardianSnapshot snapshot)
    {
        guardian = snapshot;
        actionsNeedRefresh = true;
        RenderGuardian();
        UpdateVendorCharacters();
        UpdateBuildStats();
        UpdateOverview();
    }
    static TextBlock Label(string text, double size = 13) => new() { Text = text, FontSize = size >= 24 ? 22 : size, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 3) };
    static Button ActionButton(string title, RoutedEventHandler handler)
    {
        var b = new Button { Content = title };
        b.Click += handler;
        return b;
    }
    static void Column(DataGrid grid, string title, string property, double width) => grid.Columns.Add(new DataGridTextColumn { Header = title, Binding = new System.Windows.Data.Binding(property), Width = width });
    static DockPanel Page() => new() { Margin = new Thickness(8) };
    void SetupGuardian()
    {
        var dashboard = Page();
        var intro = new StackPanel();
        intro.Children.Add(Label("Your Guardian", 25));
        guardianSummary.Foreground = Brushes.White;
        guardianSummary.TextWrapping = TextWrapping.Wrap;
        intro.Children.Add(guardianSummary);
        intro.Children.Add(Label("All DLC owned • All classes • Hunter preferred"));
        intro.Children.Add(ActionButton("Refresh Guardian & inventory", RefreshGuardian));
        intro.Children.Add(Label("Bungie's character playtime includes idle time and excludes deleted characters. It is not activity-only playtime."));
        DockPanel.SetDock(intro, Dock.Top);
        dashboard.Children.Add(intro);
        Column(characterGrid, "Class", "Class", 180);
        Column(characterGrid, "Power", "Power", 100);
        Column(characterGrid, "Character playtime", "Playtime", 250);
        dashboard.Children.Add(characterGrid);
        Tabs.Items.Insert(0, new TabItem { Header = "Dashboard", Content = dashboard });
        var inventory = Page();
        var top = new StackPanel();
        top.Children.Add(Label("Inventory & equipped rolls", 25));
        top.Children.Add(ActionButton("Refresh inventory", RefreshGuardian));
        gearSearch.ToolTip = "Search owned items and socket perks";
        top.Children.Add(Label("Search items & perks"));
        top.Children.Add(gearSearch);
        var filter = new WrapPanel();
        gearLocation.Width = 180;
        gearKind.Width = 180;
        gearKind.ItemsSource = new[] { "All gear", "Weapons", "Armor" };
        gearKind.SelectedIndex = 0;
        filter.Children.Add(gearLocation);
        filter.Children.Add(gearKind);
        top.Children.Add(filter);
        DockPanel.SetDock(top, Dock.Top);
        inventory.Children.Add(top);
        var split = new Grid();
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(3, GridUnitType.Star)
        });
        split.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(2, GridUnitType.Star)
        });
        Column(gearGrid, "Item", "Name", 220);
        Column(gearGrid, "Location", "Location", 125);
        Column(gearGrid, "Power", "Power", 70);
        Column(gearGrid, "State", "EquipmentState", 95);
        split.Children.Add(gearGrid);
        var details = new StackPanel { Margin = new Thickness(16, 0, 0, 0) };
        gearDetail.Foreground = Brushes.White;
        gearDetail.TextWrapping = TextWrapping.Wrap;
        gearDetail.Text = "Choose an item to inspect its perks, stats and source recommendations.";
        details.Children.Add(gearDetail);
        details.Children.Add(Label("Transfer destination"));
        transferTarget.MinWidth = 140;
        details.Children.Add(transferTarget);
        gearActions.Children.Add(ActionButton("Transfer", TransferGear));
        gearActions.Children.Add(ActionButton("Equip", EquipGear));
        gearActions.Children.Add(ActionButton("Lock / unlock", LockGear));
        details.Children.Add(gearActions);
        details.Children.Add(Label("Transfers use the vault. Equipped items must be unequipped in game first. Actions require a fresh inventory sync."));
        var scroll = new ScrollViewer { Content = details, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetColumn(scroll, 1);
        split.Children.Add(scroll);
        inventory.Children.Add(split);
        Tabs.Items.Insert(1, new TabItem { Header = "Inventory", Content = inventory });
        var quests = Page();
        var qt = new StackPanel();
        qt.Children.Add(Label("Quests & bounties", 25));
        qt.Children.Add(Label("Objectives reported for items currently in your inventory. Future quest steps are not inferred."));
        qt.Children.Add(questSearch);
        DockPanel.SetDock(qt, Dock.Top);
        quests.Children.Add(qt);
        questDetail.Foreground = Brushes.White;
        questDetail.TextWrapping = TextWrapping.Wrap;
        var qs = new ScrollViewer { Content = questDetail, Height = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(qs, Dock.Bottom);
        quests.Children.Add(qs);
        Column(questGrid, "Quest / bounty", "Name", 360);
        Column(questGrid, "Character", "Location", 150);
        quests.Children.Add(questGrid);
        Tabs.Items.Add(new TabItem { Header = "Quests", Content = quests });
        gearSearch.TextChanged += (_, _) => FilterGear();
        gearLocation.SelectionChanged += (_, _) => FilterGear();
        gearKind.SelectionChanged += (_, _) => FilterGear();
        questSearch.TextChanged += (_, _) => FilterGear();
        gearGrid.SelectionChanged += (_, _) => { if (gearGrid.SelectedItem is Gear g) gearDetail.Text = $"{g.Name}\n{g.Kind} • {g.Location} • {g.EquipmentState}\n\nSocket plugs (including mods / cosmetics)\n{g.Perks}\n\nAPI stats\n{g.Stats}\n\n{g.Description}\n\nSpreadsheet roll comparison\n{RollComparison.Compare(g, library)}"; };
        questGrid.SelectionChanged += (_, _) => { if (questGrid.SelectedItem is Gear g) questDetail.Text = $"{g.Name}\n{g.Description}\n\n{(g.Objectives == "" ? "Objective progress unavailable" : g.Objectives)}"; };
        guardian = GuardianCache.Load();
        RenderGuardian();
        Tabs.SelectedIndex = 0;
    }
    void RenderGuardian()
    {
        characterGrid.ItemsSource = guardian?.Characters;
        guardianSummary.Text = guardian == null ? "Connect Bungie, then refresh to load your characters and equipment." : $"{guardian.Name}\n{guardian.Items.Count(g => g.ItemType is 2 or 3)} gear items • Snapshot {guardian.SyncedAt.LocalDateTime:g}\n" + string.Join("\n", guardian.Warnings);
        gearLocation.ItemsSource = new[] { "All locations" }.Concat(guardian?.Items.Select(g => g.Location).Distinct().Order().ToList() ?? []);
        gearLocation.SelectedIndex = 0;
        transferTarget.ItemsSource = new[] { "Vault" }.Concat(guardian?.Characters.Select(c => $"{c.Class} ({c.Id})") ?? []);
        transferTarget.SelectedIndex = 0;
        gearActions.IsEnabled = !actionsNeedRefresh;
        FilterGear();
    }
    void FilterGear()
    {
        if (gearLocation.SelectedItem == null)
            return;
        var all = guardian?.Items ?? [];
        gearGrid.ItemsSource = all.Where(g => g.ItemType is 2 or 3).Where(g => gearLocation.SelectedIndex == 0 || g.Location == gearLocation.SelectedItem.ToString()).Where(g => gearKind.SelectedIndex == 0 || g.ItemType == (gearKind.SelectedIndex == 1 ? 3 : 2)).Where(g => (g.Name + " " + g.Perks).Contains(gearSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
        RefreshGearCards();
        questGrid.ItemsSource = all.Where(g => g.ItemType is 12 or 26).Where(g => g.Name.Contains(questSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    async Task LoadGuardian()
    {
        var snapshot = await api.Guardian();
        GuardianCache.Save(snapshot);
        guardian = snapshot;
        actionsNeedRefresh = false;
        RenderGuardian();
        UpdateVendorCharacters();
        UpdateBuildStats();
        UpdateOverview();
    }
    async void RefreshGuardian(object sender, RoutedEventArgs e) => await Run(async () => { await LoadGuardian(); Status.Text = "Guardian and inventory refreshed."; });
    void ResetGuardian()
    {
        GuardianCache.Clear();
        ScreenCache.Clear();
        guardian = null;
        actionsNeedRefresh = true;
        RenderGuardian();
        progressEntries.Clear();
        FilterProgress();
        VendorHistory.Clear();
        vendorChanges = "Refresh offers to record vendor snapshots.";
        currentOffers.Clear();
        vendorGrid.ItemsSource = null;
        comparisonBase = null;
        RenderComparison();
        UpdateVendorCharacters();
        UpdateBuildStats();
        UpdateOverview();
    }
    Gear SelectedAction()
    {
        if (guardian == null || actionsNeedRefresh || DateTimeOffset.Now - guardian.SyncedAt > TimeSpan.FromMinutes(5))
            throw new Exception("Refresh inventory before changing gear.");
        if (gearGrid.SelectedItem is not Gear g || g.InstanceId == "")
            throw new Exception("Select an instanced gear item first.");
        if (g.Location.Contains("Postmaster"))
            throw new Exception("Collect this item from the Postmaster in game first.");
        return g;
    }
    async Task FinishAction()
    {
        actionsNeedRefresh = true;
        gearActions.IsEnabled = false;
        try
        {
            await LoadGuardian();
            Status.Text = "Action succeeded; inventory refreshed.";
        }
        catch { Status.Text = "Action succeeded, but refresh failed. Refresh inventory before another action."; }
    }
    async Task SubmitAction(string route, object payload)
    {
        actionsNeedRefresh = true;
        gearActions.IsEnabled = false;
        try
        {
            await api.ItemAction(route, payload);
        }
        catch (Exception ex) { throw new Exception(ex.Message + " Refresh inventory before another action."); }
    }
    async void TransferGear(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        var g = SelectedAction();
        if (g.Equipped)
            throw new Exception("Unequip this item in game before transferring it.");
        if (g.TransferStatus != 0)
            throw new Exception("Bungie marks this item non-transferable. Refresh or move it in game.");
        var target = transferTarget.SelectedIndex == 0 ? "" : guardian!.Characters.ElementAt(transferTarget.SelectedIndex - 1).Id;
        if (g.CharacterId == target)
            throw new Exception("Item is already at that destination.");
        if (g.CharacterId != "")
        {
            await SubmitAction("TransferItem", new
            {
                itemReferenceHash = uint.Parse(g.Hash),
                stackSize = 1,
                transferToVault = true,
                itemId = g.InstanceId,
                characterId = g.CharacterId,
                membershipType = guardian!.MembershipType
            });
            actionsNeedRefresh = true;
            gearActions.IsEnabled = false;
        }
        if (target != "")
        {
            try
            {
                await SubmitAction("TransferItem", new
                {
                    itemReferenceHash = uint.Parse(g.Hash),
                    stackSize = 1,
                    transferToVault = false,
                    itemId = g.InstanceId,
                    characterId = target,
                    membershipType = guardian!.MembershipType
                });
            }
            catch { await FinishAction(); throw new Exception("Transfer to the character failed. The item may be in your vault; refresh before retrying."); }
        }
        await FinishAction();
    });
    async void EquipGear(object sender, RoutedEventArgs e) => await Run(async () => { var g = SelectedAction(); if (g.CharacterId == "") throw new Exception("Transfer the item to a character before equipping it."); if (g.Equipped) throw new Exception("Already equipped."); await SubmitAction("EquipItem", new { itemId = g.InstanceId, characterId = g.CharacterId, membershipType = guardian!.MembershipType }); await FinishAction(); });
    async void LockGear(object sender, RoutedEventArgs e) => await Run(async () => { var g = SelectedAction(); if (!g.Lockable) throw new Exception("Bungie marks this item as not lockable."); var character = g.CharacterId != "" ? g.CharacterId : guardian!.Characters.First().Id; await SubmitAction("SetLockState", new { state = !g.Locked, itemId = g.InstanceId, characterId = character, membershipType = guardian!.MembershipType }); await FinishAction(); });
}






