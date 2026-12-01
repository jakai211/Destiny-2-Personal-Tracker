using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public partial class MainWindow
{
    readonly WrapPanel overviewMetrics = new(); bool overviewReady;
    void SetupModernShell()
    {
        var dashboard = Tabs.Items.Cast<TabItem>().First(t => t.Header.ToString() == "Dashboard");
        var page = Page();
        var content = new StackPanel();
        var hero = new StackPanel();
        hero.Children.Add(new TextBlock { Text = "YOUR COLLECTION, IN FOCUS", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(211, 164, 232)), Margin = new Thickness(0, 0, 0, 12) });
        hero.Children.Add(Label("Welcome back, Guardian.", 34));
        hero.Children.Add(Label("Explore your arsenal, discover what’s missing, and build around the gear you own.", 16));
        var actions = new WrapPanel();
        actions.Children.Add(ActionButton("Refresh Guardian", RefreshGuardian));
        actions.Children.Add(ActionButton("Open inventory", (_, _) => NavigateTab("Inventory")));
        actions.Children.Add(ActionButton("Explore The Archive", (_, _) => NavigateTab("The Archive")));
        hero.Children.Add(actions);
        content.Children.Add(new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(28), Margin = new Thickness(0, 0, 0, 20), Background = new LinearGradientBrush(Color.FromArgb(180, 57, 32, 77), Color.FromArgb(80, 24, 37, 55), 30), BorderBrush = new SolidColorBrush(Color.FromRgb(76, 52, 96)), BorderThickness = new Thickness(1), Child = HeroGeometry(hero) });
        content.Children.Add(overviewMetrics);
        content.Children.Add(Label("Your characters", 22));
        if (characterGrid.Parent is Panel parent)
            parent.Children.Remove(characterGrid);
        characterGrid.MinHeight = 160;
        characterGrid.MaxHeight = 260;
        content.Children.Add(characterGrid);
        content.Children.Add(Label("All expansions owned • All classes • Hunter preferred", 14));
        if (guardianSummary.Parent is Panel summaryParent)
            summaryParent.Children.Remove(guardianSummary);
        guardianSummary.Margin = new Thickness(0, 12, 0, 8);
        content.Children.Add(guardianSummary);
        content.Children.Add(Label("Playtime is Bungie’s character time, including idle time. Deleted characters are excluded.", 12));
        page.Children.Add(new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        dashboard.Content = page;
        overviewReady = true;
        UpdateOverview();
    }

    static Grid HeroGeometry(StackPanel content)
    {
        var root = new Grid { ClipToBounds = true };
        var glyphs = new Canvas { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Width = 340, Height = 210, Opacity = 0.22 };
        foreach (var radius in new[] { 85.0, 125.0, 165.0 })
        {
            var orbit = new System.Windows.Shapes.Ellipse { Width = radius * 2, Height = radius * 2, Stroke = new SolidColorBrush(Color.FromRgb(187, 132, 216)), StrokeThickness = 1 };
            Canvas.SetLeft(orbit, 170 - radius);
            Canvas.SetTop(orbit, 100 - radius);
            glyphs.Children.Add(orbit);
        }
        var axis = new System.Windows.Shapes.Line { X1 = 0, Y1 = 190, X2 = 330, Y2 = 0, Stroke = Brushes.Plum, StrokeThickness = 1 };
        glyphs.Children.Add(axis);
        root.Children.Add(glyphs);
        root.Children.Add(content);
        return root;
    }
    internal void NavigateTab(string name)
    {
        if (navigation.TryGetValue(name, out var entry))
        {
            Tabs.SelectedItem = entry.Group;
            if (entry.Sub != null)
                entry.Sub.SelectedItem = entry.Page;
        }
        else
            Tabs.SelectedItem = Tabs.Items.Cast<TabItem>().First(t => t.Header.ToString() == name);
    }
    void UpdateOverview()
    {
        if (!overviewReady)
            return;
        overviewMetrics.Children.Clear();
        void Metric(string title, string value, string note)
        {
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(172, 157, 190)) });
            body.Children.Add(new TextBlock { Text = value, FontSize = 30, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, Margin = new Thickness(0, 10, 0, 5) });
            body.Children.Add(new TextBlock { Text = note, Foreground = new SolidColorBrush(Color.FromRgb(172, 157, 190)), TextWrapping = TextWrapping.Wrap });
            overviewMetrics.Children.Add(new Border { Width = 210, MinHeight = 130, Margin = new Thickness(0, 0, 14, 14), Padding = new Thickness(20), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromRgb(29, 27, 40)), BorderBrush = new SolidColorBrush(Color.FromRgb(52, 45, 68)), BorderThickness = new Thickness(1), Child = body });
        }
        Metric("Owned gear", guardian == null ? "—" : guardian.Items.Count(g => g.ItemType is 2 or 3).ToString("N0"), "Vault and characters");
        Metric("Characters", guardian == null ? "—" : guardian.Characters.Count.ToString(), "All classes in one place");
        Metric("Missing weapons", catalog.Count == 0 ? "—" : Library.Latest(catalog).Count(w => w.Collection == "Not collected").ToString("N0"), "Latest catalog versions");
        Metric("Reference icons", IconLibrary.All.Count.ToString("N0"), "Available offline");
    }
}
