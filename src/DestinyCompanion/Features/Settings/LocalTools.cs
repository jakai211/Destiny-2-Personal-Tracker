using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public record VendorObservation(string CharacterId, DateTimeOffset CheckedAt, List<ProgressEntry> Offers);
public static class VendorHistory
{
    static string PathName => Path.Combine(Settings.Folder, "vendor-history.json");
    public static List<VendorObservation> Read() => File.Exists(PathName) ? JsonSerializer.Deserialize<List<VendorObservation>>(File.ReadAllText(PathName)) ?? [] : [];
    public static string Record(string character, List<ProgressEntry> offers)
    {
        var history = Read();
        var previous = history.LastOrDefault(h => h.CharacterId == character);
        history.Add(new(character, DateTimeOffset.Now, offers));
        history = history.TakeLast(15).ToList();
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(PathName + ".tmp", JsonSerializer.Serialize(history));
        File.Move(PathName + ".tmp", PathName, true);
        if (previous == null)
            return "First saved offer snapshot for this character.";
        static string Key(ProgressEntry o) => o.Source + "|" + o.ItemHash + "|" + o.Name;
        var old = previous.Offers.Select(Key).ToHashSet();
        var fresh = offers.Select(Key).ToHashSet();
        var added = offers.Where(o => !old.Contains(Key(o))).ToList();
        var removed = previous.Offers.Where(o => !fresh.Contains(Key(o))).ToList();
        return $"Compared with {previous.CheckedAt.LocalDateTime:g}: {added.Count} added offers, {removed.Count} removed offers.\n\nAdded\n" + string.Join("\n", added.Select(o => o.Source + ": " + o.Name)) + "\n\nRemoved\n" + string.Join("\n", removed.Select(o => o.Source + ": " + o.Name)) + "\n\nObservations compare vendor and item identity. Price, quantity and purchase-condition changes are not included. Snapshots do not predict future rotations.";
    }
    public static void Clear()
    {
        if (File.Exists(PathName))
            File.Delete(PathName);
    }
}
public partial class MainWindow
{
    string vendorChanges = "Refresh offers to record and compare vendor snapshots.";
    void SetupLocalTools()
    {
        var page = Page();
        var stack = new StackPanel();
        stack.Children.Add(Label("Your local data", 25));
        stack.Children.Add(Label("Credentials remain encrypted for your Windows user. Exported backups below contain drafts and availability notes, never sign-in tokens or API keys."));
        stack.Children.Add(ActionButton("Export drafts & availability backup", ExportPersonalBackup));
        stack.Children.Add(ActionButton("Open local data folder", (_, _) => { Directory.CreateDirectory(Settings.Folder); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Settings.Folder) { UseShellExecute = true }); }));
        stack.Children.Add(Label("Starting on another computer", 20));
        stack.Children.Add(Label("Copy the portable DestinyCompanion.exe to the other Windows PC. Enter your Bungie application credentials in Connection, then sign in again. To move drafts and availability notes, close the app and copy the corresponding JSON files from your backup into the local data folder. Keep a copy of existing files before replacing them."));
        stack.Children.Add(Label("Update the app", 20));
        stack.Children.Add(Label("Extract a new release into a separate folder and launch its DestinyCompanion.exe. Your existing local settings, drafts and notes are reused. An automatic updater is not included."));
        stack.Children.Add(Label("Reading long information", 20));
        stack.Children.Add(Label("Drag the dividers between lists and details to make either area larger. Double-click a row for a separate, resizable reading window. You can select and copy text from that window."));
        page.Children.Add(new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Tabs.Items.Add(new TabItem { Header = "Help & data", Content = page });
    }
    void ExportPersonalBackup(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "ZIP backup (*.zip)|*.zip", FileName = $"Destiny-personal-backup-{DateTime.Now:yyyy-MM-dd}.zip" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            using (var file = File.Create(dialog.FileName))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                foreach (var name in new[] { "loadouts.json", "availability.json" })
                {
                    var source = Path.Combine(Settings.Folder, name);
                    if (File.Exists(source))
                        zip.CreateEntryFromFile(source, name);
                }
                using var writer = new StreamWriter(zip.CreateEntry("README.txt").Open());
                writer.Write("Personal draft and availability backup. Credentials and account snapshots are excluded. Close Destiny Companion before restoring JSON files into its local data folder. Back up existing files first.");
            }
            Status.Text = "Personal backup exported without credentials.";
        }
        catch (IOException) { Status.Text = "Backup could not be written. Choose another destination."; }
    }
}

