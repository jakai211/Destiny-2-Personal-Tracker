using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace DestinyCompanion;

public partial class MainWindow
{
    readonly Grid inventoryColumns = new(); bool inventoryBoardReady; Point inventoryDragStart;
    void SetupInventoryBoard()
    {
        var tab = Tabs.Items.Cast<TabItem>().First(t => t.Header.ToString() == "Inventory");
        var page = Page();
        var head = new StackPanel();
        head.Children.Add(Label("Your arsenal", 28));
        head.Children.Add(Label("Drag gear between characters and the vault. Click a tile for details; double-click for the full report. Equipped items need a safe source replacement."));
        var filters = new WrapPanel();
        filters.Children.Add(ActionButton("Refresh Guardian", RefreshGuardian));
        if (gearSearch.Parent is Panel searchParent)
            searchParent.Children.Remove(gearSearch);
        gearSearch.Width = 320;
        filters.Children.Add(gearSearch);
        if (gearKind.Parent is Panel kindParent)
            kindParent.Children.Remove(gearKind);
        filters.Children.Add(gearKind);
        head.Children.Add(filters);
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        // Preserve the existing selected-item controls and loadout selection behind the board.
        if (gearDetail.Parent is StackPanel details && details.Parent is ScrollViewer scroll)
        {
            scroll.Content = null;
            var drawer = new Expander { Header = "Selected item • perks, actions & comparison", Foreground = Brushes.Plum, Content = new ScrollViewer { Content = details, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, Margin = new Thickness(0, 10, 0, 0) };
            DockPanel.SetDock(drawer, Dock.Bottom);
            page.Children.Add(drawer);
        }
        page.Children.Add(new ScrollViewer { Content = inventoryColumns, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });
        tab.Content = page;
        gearLocation.SelectedIndex = 0;
        inventoryBoardReady = true;
        RenderInventoryBoard();
    }
    void RenderInventoryBoard()
    {
        if (!inventoryBoardReady)
            return;
        inventoryColumns.Children.Clear();
        inventoryColumns.ColumnDefinitions.Clear();
        var characters = guardian?.Characters ?? [];
        var locations = characters.Select(c => (Id: c.Id, Name: c.Class, Character: (GuardianCharacter?)c)).Append((Id: "", Name: "Vault", Character: (GuardianCharacter?)null)).ToList();
        var filtered = (gearGrid.ItemsSource as IEnumerable<Gear> ?? []).ToList();
        for (var index = 0; index < locations.Count; index++)
        {
            var location = locations[index];
            inventoryColumns.ColumnDefinitions.Add(new()
            {
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = 180
            });
            var column = new DockPanel { Margin = new Thickness(0, 0, 10, 0), Background = new SolidColorBrush(Color.FromArgb(90, 35, 29, 48)), AllowDrop = true };
            Grid.SetColumn(column, index);
            inventoryColumns.Children.Add(column);
            var title = new StackPanel { Margin = new Thickness(10) };
            title.Children.Add(Label(location.Name, 20));
            if (location.Character != null)
            {
                title.Children.Add(Label("Power " + location.Character.Power, 12));
                var character = location.Character;
                title.Children.Add(ActionButton("Equip highest Power", (_, _) => EquipStrongest(character)));
            }
            title.Children.Add(Label(filtered.Count(g => g.CharacterId == location.Id) + " matching items", 12));
            DockPanel.SetDock(title, Dock.Top);
            column.Children.Add(title);
            var content = new StackPanel { Margin = new Thickness(6) };
            foreach (var group in filtered.Where(g => g.CharacterId == location.Id).GroupBy(g => g.Location.Contains("Postmaster") ? "Postmaster" : PowerMath.Slots.FirstOrDefault(s => s.Hash == g.Bucket)?.Name ?? g.Kind).OrderBy(g => { var slot = Array.FindIndex(PowerMath.Slots, s => s.Name == g.Key); return slot >= 0 ? slot : 99; }).ThenBy(g => g.Key))
            {
                var slotRow = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
                var slotLabel = Label(group.Key, 11);
                slotLabel.Width = 66;
                slotLabel.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(slotLabel, Dock.Left);
                slotRow.Children.Add(slotLabel);
                var tiles = new WrapPanel();
                foreach (var item in group.OrderByDescending(g => g.Equipped).ThenByDescending(PowerMath.Value))
                {
                    var tile = InventoryTile(item);
                    tiles.Children.Add(tile);
                }
                slotRow.Children.Add(tiles);
                content.Children.Add(slotRow);
            }
            column.Children.Add(new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            column.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(typeof(Gear)) && e.Data.GetData(typeof(Gear)) is Gear g && g.CharacterId != location.Id && !g.Location.Contains("Postmaster") ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
            column.Drop += (_, e) => { if (e.Data.GetData(typeof(Gear)) is Gear g && g.CharacterId != location.Id) DropInventoryItem(g, location.Id); e.Handled = true; };
        }
    }
    FrameworkElement InventoryTile(Gear item)
    {
        var body = new StackPanel();
        var picture = IconLibrary.Picture(item.IconPath, 36);
        picture.Margin = new Thickness(0);
        body.Children.Add(picture);
        body.Children.Add(new TextBlock { Text = item.Power, Foreground = Brushes.Gold, HorizontalAlignment = HorizontalAlignment.Center });
        var tile = new Border { Width = 48, Padding = new Thickness(3), Margin = new Thickness(2), CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Color.FromRgb(35, 30, 47)), BorderBrush = item.Equipped ? Brushes.Plum : new SolidColorBrush(Color.FromRgb(71, 57, 86)), BorderThickness = new Thickness(item.Equipped ? 2 : 1), Child = body, ToolTip = item.Name + "\nPower: " + item.Power + "\n" + item.Location + " • " + item.EquipmentState, Focusable = true };
        ToolTipService.SetInitialShowDelay(tile, 200);
        ToolTipService.SetShowDuration(tile, 30000);
        tile.MouseLeftButtonDown += (_, e) => { inventoryDragStart = e.GetPosition(tile); gearGrid.SelectedItem = item; RenderPerkCards(); if (e.ClickCount == 2) ShowReadingWindow(item.Name + "\n\n" + item.Stats + "\n\n" + item.Perks); };
        tile.MouseMove += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) { var point = e.GetPosition(tile); if (Math.Abs(point.X - inventoryDragStart.X) > SystemParameters.MinimumHorizontalDragDistance || Math.Abs(point.Y - inventoryDragStart.Y) > SystemParameters.MinimumVerticalDragDistance) DragDrop.DoDragDrop(tile, new DataObject(typeof(Gear), item), DragDropEffects.Move); } };
        tile.KeyDown += (_, e) => { if (e.Key == Key.Enter) { gearGrid.SelectedItem = item; RenderPerkCards(); ShowReadingWindow(item.Name + "\n\n" + item.Stats + "\n\n" + item.Perks); } };
        return tile;
    }
}
