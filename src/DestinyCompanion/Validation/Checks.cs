using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace DestinyCompanion;

public static class Checks
{
    public static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        var results = new List<string>();
        void Check(bool ok, string name)
        {
            if (!ok)
                throw new Exception("FAILED: " + name);
            results.Add("PASS: " + name);
        }
        Check(IconLibrary.All.Count == 1418, "All supplied icons bundled");
        Check(IconLibrary.Find("Abeyant Leap", "armor") != null, "Exotic armor icon resolves by category");
        var lib = Library.Load();
        Check(lib.Count == 1088, "Imported recommendation count");
        Check(Library.Damage().Count == 465, "Imported damage scenario count");
        Check(lib.Select(w => w.Id).Distinct().Count() == lib.Count, "Stable unique recommendation IDs");
        var old = new Weapon { Name = "Example", Hash = "900", Collectible = "1", Season = 10, ManifestIndex = 100, Collection = "Owned" };
        var latest = new Weapon { Name = "Example", Hash = "100", Collectible = "2", Season = 20, ManifestIndex = 200, Collection = "Not collected" };
        Check(Library.Latest([old, latest]).Single().Hash == "100", "Newest season wins, not numeric item hash or old ownership");
        var rec = new Weapon { Name = "example" };
        Library.Match([rec], [latest, old]);
        Check(rec.Hash == "100" && rec.Collection == "Not collected", "Recommendation uses newest version collection status");
        Check(Library.Latest([new Weapon { Name = "Same", Hash = "1", ManifestIndex = 1 }, new Weapon { Name = "Same", Hash = "2", ManifestIndex = 2 }]).Single().VersionNote.Contains("estimate"), "Missing release data labels heuristic explicitly");
        Check(Library.Latest([new Weapon { Name = "Mixed", Hash = "old", Season = 20, ManifestIndex = 100 }, new Weapon { Name = "Mixed", Hash = "new", Season = 0, ManifestIndex = 500 }]).Single().Hash == "new", "Unknown newer watermark does not automatically lose to known old season");
        Check(!Library.Filter(lib, "", "All categories", false, false).Any(w => w.Speedrun), "Speedrun opt-in default");
        Check(Library.Filter(lib, "hezen", "All categories", false, false).Any(), "Case-insensitive weapon search");
        Check(Library.CollectionStatus([1], false) == "Not collected", "NotAcquired flag");
        Check(Library.CollectionStatus([0], false) == "Collected; not owned", "Collected versus owned");
        Check(Library.CollectionStatus([], false) == "Unknown", "Missing profile data stays unknown");
        Check(Library.CollectionStatus([5], false) == "Unknown", "Invisible collectibles are not missing targets");
        Check(Library.CollectionStatus([1, 0], false) == "Collected; not owned", "Character collection aggregation");
        Check(Library.CollectionStatus([], true) == "Owned", "Inventory ownership evidence");
        var path = Path.Combine(folder, "test-goals.db");
        using (var store = new Store(path))
        {
            store.Save(new("test", "Test target", "High", "Planned", "step one"));
            store.Save(new("test", "Test target", "Low", "Completed", "done"));
            Check(store.All().Single().Status == "Completed", "Goal update does not duplicate");
        }
        using (var store = new Store(path))
        {
            Check(store.All().Single().Notes == "done", "SQLite persistence after reopen");
            store.Remove("test");
            Check(store.All().Count == 0, "Goal deletion");
        }
        Check(Bungie.ValidateCallback("https://localhost:57463/callback?code=abc&state=xyz", "https://localhost:57463/callback", "xyz") == "abc", "Valid OAuth callback");
        foreach (var input in new[] { "https://evil.example/callback?code=abc&state=xyz", "https://localhost:57463/callback?code=abc&state=wrong", "https://localhost:57463/callback?code=abc&state=xyz&state=xyz" })
        {
            var rejected = false;
            try
            {
                Bungie.ValidateCallback(input, "https://localhost:57463/callback", "xyz");
            }
            catch { rejected = true; }
            Check(rejected, "Reject invalid callback");
        }
        Check(LoadoutAnalysis.Describe([new Gear { Name = "A", Bucket = "1", ItemType = 2, ClassType = 0, Exotic = true }, new Gear { Name = "B", Bucket = "1", ItemType = 2, ClassType = 1, Exotic = true }]).Contains("Slot conflict"), "Loadout duplicate slot detection");
        Check(LoadoutAnalysis.Describe([new Gear { ItemType = 2, Stats = "Health: 12" }, new Gear { ItemType = 2, Stats = "Health: 8" }]).Contains("Health: 20"), "Loadout reported armor stat sums");
        var armor = Enumerable.Range(1, 5).Select(i => new Gear { InstanceId = i.ToString(), Bucket = i.ToString(), ClassType = 1, ItemType = 2, Stats = "Health: 10" }).ToList();
        armor.Add(new Gear { InstanceId = "ex1", Bucket = "1", ClassType = 1, ItemType = 2, Stats = "Health: 30", Exotic = true });
        armor.Add(new Gear { InstanceId = "ex2", Bucket = "2", ClassType = 1, ItemType = 2, Stats = "Health: 40", Exotic = true });
        var optimized = ArmorPlanner.Optimize(armor, 1, "Health");
        Check(optimized.Count == 5 && optimized.Count(g => g.Exotic) == 1 && optimized.Sum(g => ArmorPlanner.Stats(g)["Health"]) == 80, "Armor planner finds global best under exotic limit");
        var missingSlot = false;
        try
        {
            ArmorPlanner.Optimize(armor.Where(g => g.Bucket != "5"), 1, "Health");
        }
        catch { missingSlot = true; }
        Check(missingSlot, "Armor planner rejects incomplete slot coverage");
        using (var members = System.Text.Json.JsonDocument.Parse("""{"destinyMemberships":[{"membershipId":"a","membershipType":3,"crossSaveOverride":0},{"membershipId":"b","membershipType":6,"crossSaveOverride":0}]}"""))
        {
            var accountApi = new Bungie(new Settings { MembershipId = "b", MembershipType = 6 });
            Check(accountApi.SelectMembership(members.RootElement).GetProperty("membershipId").GetString() == "b", "Explicit membership selection respected");
            var ambiguous = false;
            try
            {
                new Bungie(new Settings()).SelectMembership(members.RootElement);
            }
            catch { ambiguous = true; }
            Check(ambiguous, "Ambiguous membership requires selection");
        }
        var parsed = ReferenceFields.Parse("Mechanics: Two stages\nSecond line\n\nPhase: 30");
        Check(parsed["Mechanics"] == "Two stages\nSecond line" && parsed["Phase"] == "30", "Boss reference parsing preserves multiline conditions");
        var grouped = SourceExplorer.Group([new AcquisitionRow("1", "Missing", "Rockets", "Not collected", "S", "Raid", "Unknown", "", "", ""), new AcquisitionRow("2", "Owned", "Rockets", "Owned", "S", "Raid", "Unknown", "", "", "")]);
        Check(grouped.Single().Missing == 1 && grouped.Single().Recommended == 1, "Source browser excludes owned weapons");
        var sample = GuardianChecks.Run(Check);
        PowerChecks.Run(Check);
        Task.Run(() => NetworkChecks.Run(Check)).GetAwaiter().GetResult();
        var compare = RollComparison.Compare(new Gear { Name = "Example", PlugNames = ["First perk", "Second perk"] }, [new Weapon { Name = "Example", Perks = "Perk 1:\nFirst perk\nOther perk\n\nPerk 2:\nSecond perk" }]);
        Check(compare.Contains("Column 1 matches: First perk") && compare.Contains("Column 2 matches: Second perk"), "Owned inserted perks compared to source alternatives");
        new AppearancePreferences(85).Save();
        Check(AppearancePreferences.Load().Zoom == 85, "Interface zoom persists");
        new AppearancePreferences(100).Save();
        Check(AppearancePreferences.Clamp(10) == 70 && AppearancePreferences.Clamp(200) == 125, "Zoom stays within usable bounds");
        var window = new MainWindow();
        window.Show();
        Check(window.Tabs.Items.Count == 6 && window.NavigationPages.Count() == 19, "All pages retained in six navigation groups");
        window.SetInterfaceZoom(85);
        window.UpdateLayout();
        Check(((ScaleTransform)window.AppLayout.LayoutTransform).ScaleX == 0.85, "Interface zoom updates layout");
        window.SetInterfaceZoom(100);
        window.PreviewGuardian(PowerChecks.Fixture());
        window.PreviewVisualSelection();
        window.DamageGrid.SelectedIndex = 0;
        window.NavigateTab("Weapons");
        window.UpdateLayout();
        var search = (TextBox)window.FindName("Search");
        search.Text = "Hezen";
        var grid = (DataGrid)window.FindName("Weapons");
        Check(grid.Items.Count > 0, "Window search populates results");
        grid.SelectedIndex = 0;
        window.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var output = File.Create(Path.Combine(folder, "preview.png")))
            encoder.Save(output);
        foreach (var tab in window.NavigationPages)
        {
            window.NavigateTab(tab.Header.ToString()!);
            window.UpdateLayout();
            var shot = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            shot.Render(window);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(shot));
            using var output = File.Create(Path.Combine(folder, tab.Header + ".png"));
            png.Save(output);
        }
        window.Close();
        results.Add("PASS: WPF startup, all tab layouts and detail selection");
        File.WriteAllLines(Path.Combine(folder, "tests.txt"), results);
    }
}



