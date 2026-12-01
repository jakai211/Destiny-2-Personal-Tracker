using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace DestinyCompanion;

public record IconAsset(string Name, string Category, string Path);
public static class IconLibrary
{
    public static readonly List<IconAsset> All = Load();
    static List<IconAsset> Load()
    {
        var file = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "asset-index.json");
        if (!File.Exists(file))
            return [];
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        return doc.RootElement.EnumerateArray().Select(e => new IconAsset(e.GetProperty("name").GetString()!, e.GetProperty("category").GetString()!, e.GetProperty("path").GetString()!)).ToList();
    }
    static string Key(string text) => new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static readonly Lazy<Dictionary<string, List<IconAsset>>> ExactIndex = new(() => MakeIndex(false));
    static readonly Lazy<Dictionary<string, List<IconAsset>>> NormalIndex = new(() => MakeIndex(true));
    static Dictionary<string, List<IconAsset>> MakeIndex(bool normalized)
    {
        var index = new Dictionary<string, List<IconAsset>>(StringComparer.OrdinalIgnoreCase);
        foreach (var asset in All)
        foreach (var category in new[] { "", asset.Category })
        {
            var key = category + "|" + (normalized ? Key(asset.Name) : asset.Name);
            if (!index.TryGetValue(key, out var matches))
                index[key] = matches = [];
            matches.Add(asset);
        }
        return index;
    }
    public static string? Find(string name, string category = "")
    {
        var matches = ExactIndex.Value.GetValueOrDefault(category + "|" + name);
        if (matches == null)
            matches = NormalIndex.Value.GetValueOrDefault(category + "|" + Key(name));
        return matches?.Count == 1 ? System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", matches[0].Path) : null;
    }
    public static FrameworkElement Picture(string? path, int size = 64)
    {
        if (path != null && File.Exists(path))
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path);
            image.DecodePixelWidth = size * 2;
            image.EndInit();
            image.Freeze();
            return new Image { Source = image, Width = size, Height = size, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 14, 0) };
        }
        return new Border { Width = size, Height = size, Background = new SolidColorBrush(Color.FromRgb(57, 43, 72)), Margin = new Thickness(0, 0, 14, 0), Child = new TextBlock { Text = "◇", FontSize = 30, Foreground = Brushes.Plum, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, ToolTip = "No unambiguous local icon match" };
    }
}
public partial class Gear
{
}
public partial class MainWindow
{
    internal void PreviewVisualSelection()
    {
        gearCards.SelectedIndex = 0;
        encyclopediaList.SelectedIndex = 0;
    }
    readonly ListBox gearCards = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
    readonly StackPanel perkCards = new();
    void SetupVisualInventory()
    {
        if (gearGrid.Parent is not Grid grid)
            return;
        grid.Children.Remove(gearGrid);
        gearGrid.Visibility = Visibility.Collapsed;
        grid.Children.Add(gearGrid);
        gearCards.ItemsPanel = (ItemsPanelTemplate)System.Windows.Markup.XamlReader.Parse("<ItemsPanelTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><WrapPanel/></ItemsPanelTemplate>");
        gearCards.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse("""
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Border Width="148" MinHeight="186" Padding="10" Margin="3" CornerRadius="8" Background="#241E32" BorderBrush="#655079" BorderThickness="1"><StackPanel><Grid Height="96"><TextBlock Text="◇" Foreground="#C5A2DA" FontSize="48" HorizontalAlignment="Center" VerticalAlignment="Center"/><Image Source="{Binding IconPath}" Stretch="Uniform"/></Grid><TextBlock Text="{Binding Name}" Foreground="White" FontWeight="SemiBold" TextWrapping="Wrap" Margin="0,8,0,5"/><TextBlock Text="{Binding Power}" Foreground="#E1B970"/><TextBlock Text="{Binding Location}" Foreground="#BCACC9" TextWrapping="Wrap"/><TextBlock Text="{Binding EquipmentState}" Foreground="#DC9ED4"/></StackPanel></Border></DataTemplate>
""");
        var selectedStyle = new Style(typeof(ListBoxItem), (Style)FindResource("ModernListItem"));
        selectedStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        selectedStyle.Setters.Add(new Setter(Control.MarginProperty, new Thickness(2)));
        selectedStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        gearCards.ItemContainerStyle = selectedStyle;
        ScrollViewer.SetHorizontalScrollBarVisibility(gearCards, ScrollBarVisibility.Disabled);
        grid.Children.Add(gearCards);
        if (gearDetail.Parent is StackPanel details)
        {
            details.Children.Insert(Math.Min(5, details.Children.Count), perkCards);
        }
        gearCards.SelectionChanged += (_, _) => { gearGrid.SelectedItem = gearCards.SelectedItem; RenderPerkCards(); };
        gearCards.MouseDoubleClick += (_, _) => { if (gearGrid.SelectedItem is Gear g) ShowReadingWindow(gearDetail.Text + "\n\n" + g.Perks + "\n\n" + RollComparison.Compare(g, library)); };
        RefreshGearCards();
    }
    void RefreshGearCards()
    {
        RenderInventoryBoard();
        UpdatePower();
        var selected = gearCards.SelectedItem as Gear;
        gearCards.ItemsSource = gearGrid.ItemsSource;
        if (selected != null)
            gearCards.SelectedItem = gearCards.Items.Cast<Gear>().FirstOrDefault(g => g.InstanceId == selected.InstanceId);
    }
    void RenderPerkCards()
    {
        perkCards.Children.Clear();
        if (gearGrid.SelectedItem is not Gear g)
            return;
        gearDetail.Text = $"{g.Name}\n{g.Kind} • {g.Location} • {g.EquipmentState}\n\n{g.Description}\n\nReported stats\n{g.Stats}";
        perkCards.Children.Add(Label("Perks & socket effects", 20));
        foreach (var entry in g.Perks.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var split = entry.Split(" — ", 2);
            var name = split[0];
            var clean = name.Replace(" (inactive)", "");
            perkCards.Children.Add(InformationCard(clean, split.Length > 1 ? split[1] : "Definition not supplied.", IconLibrary.Find(clean), name.Contains("(inactive)") ? "Inactive socket" : "Inserted socket"));
        }
        var alternatives = g.SocketOptions.Where(o => !o.Inserted).GroupBy(o => o.Socket);
        foreach (var socket in alternatives)
        {
            var panel = new StackPanel();
            foreach (var option in socket)
                panel.Children.Add(InformationCard(option.Name, option.Description, IconLibrary.Find(option.Name), option.CanInsert ? "Insertion requirements met" : "Insertion requirements not met"));
            perkCards.Children.Add(new Expander { Header = $"Socket {socket.Key + 1} • {socket.Count()} alternate options", Foreground = Brushes.Plum, Margin = new Thickness(0, 10, 0, 10), Content = panel });
        }
        perkCards.Children.Add(Label("Source roll comparison", 18));
        perkCards.Children.Add(Label(RollComparison.Compare(g, library) + "\n\n" + RollComparison.Alternates(g, library)));
    }
    static Border InformationCard(string name, string definition, string? icon, string subtitle = "")
    {
        var row = new DockPanel();
        var picture = IconLibrary.Picture(icon);
        DockPanel.SetDock(picture, Dock.Left);
        row.Children.Add(picture);
        var words = new StackPanel();
        words.Children.Add(Label(name, 17));
        if (subtitle != "")
            words.Children.Add(new TextBlock { Text = subtitle, Foreground = Brushes.Plum, TextWrapping = TextWrapping.Wrap });
        words.Children.Add(Label(definition));
        row.Children.Add(words);
        return new Border { Background = new SolidColorBrush(Color.FromRgb(35, 29, 48)), BorderBrush = new SolidColorBrush(Color.FromRgb(71, 52, 89)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Margin = new Thickness(0, 3, 0, 3), Child = row };
    }
}


