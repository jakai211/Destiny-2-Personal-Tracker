using System.Windows.Controls;
namespace DestinyCompanion;

public partial class MainWindow
{
    readonly Dictionary<string, (TabItem Group, TabControl? Sub, TabItem Page)> navigation = new();
    internal IEnumerable<TabItem> NavigationPages => navigation.Values.Select(v => v.Page);
    void SetupGroupedNavigation()
    {
        var pages = Tabs.Items.Cast<TabItem>().ToDictionary(t => t.Header.ToString()!);
        Tabs.Items.Clear();
        void Group(string title, params string[] names)
        {
            var found = names.Where(pages.ContainsKey).Select(n => pages[n]).ToList();
            if (found.Count == 0)
                return;
            if (found.Count == 1)
            {
                var page = found[0];
                Tabs.Items.Add(page);
                navigation[page.Header.ToString()!] = (page, null, page);
                return;
            }
            var sub = new TabControl { Style = (System.Windows.Style)FindResource("SubTabs") };
            var group = new TabItem { Header = title, Content = sub };
            Tabs.Items.Add(group);
            foreach (var page in found)
            {
                sub.Items.Add(page);
                navigation[page.Header.ToString()!] = (group, sub, page);
            }
            sub.SelectedIndex = 0;
            sub.SelectionChanged += (_, e) => { if (e.Source == sub && !busy && sub.SelectedItem is TabItem page) Status.Text = title + " / " + page.Header + " • Saved data until refreshed"; };
        }
        Group("Dashboard", "Dashboard");
        Group("Arsenal", "Inventory", "Power", "Loadouts", "Armor studio");
        Group("Collection", "Weapons", "Missing weapons", "Sources", "Vendors");
        Group("Library", "The Archive", "Reference", "Boss intel", "Damage reference");
        Group("Progress", "Quests", "Completion", "Goals");
        Group("Settings", "Appearance", "Connection", "Help & data");
        foreach (var page in pages.Values.Where(p => !navigation.ContainsKey(p.Header.ToString()!)))
        {
            Tabs.Items.Add(page);
            navigation[page.Header.ToString()!] = (page, null, page);
        }
        Tabs.SelectedIndex = 0;
    }
}
