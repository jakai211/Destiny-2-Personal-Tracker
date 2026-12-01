using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public record AvailabilityEvidence(string Status, string Evidence, DateTimeOffset CheckedAt);
public static class AvailabilityStore
{
    static string FileName => Path.Combine(Settings.Folder, "availability.json");
    public static Dictionary<string, AvailabilityEvidence> Load()
    {
        if (!File.Exists(FileName))
            return [];
        return JsonSerializer.Deserialize<Dictionary<string, AvailabilityEvidence>>(File.ReadAllText(FileName)) ?? [];
    }
    public static void Save(string hash, AvailabilityEvidence evidence)
    {
        var all = Load();
        all[hash] = evidence;
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(all));
        File.Move(FileName + ".tmp", FileName, true);
    }
}
public partial class MainWindow
{
    readonly ComboBox availabilityChoice = new() { ItemsSource = new[] { "Unknown", "Obtainable", "Rotation dependent", "Currently unobtainable" }, SelectedIndex = 0 }; readonly TextBox availabilityEvidence = new() { ToolTip = "Source link or verification notes", AcceptsReturn = true, Height = 65 };
    void SetupAvailability()
    {
        if (WeaponDetail.Parent is not StackPanel panel)
            return;
        panel.Children.Add(Label("Availability verification", 18));
        panel.Children.Add(Label("Save your verified status for this exact weapon version. The date and evidence remain visible; this is not an automatic live classification."));
        panel.Children.Add(availabilityChoice);
        panel.Children.Add(availabilityEvidence);
        panel.Children.Add(ActionButton("Save availability note", SaveAvailability));
        Weapons.SelectionChanged += (_, _) => { if (Weapons.SelectedItem is not Weapon w) return; try { var evidence = AvailabilityStore.Load().GetValueOrDefault(w.Hash); availabilityChoice.SelectedItem = evidence?.Status ?? "Unknown"; availabilityEvidence.Text = evidence?.Evidence ?? ""; if (evidence != null) WeaponDetail.Text += $"\n\nUser-verified availability: {evidence.Status}\nChecked: {evidence.CheckedAt.LocalDateTime:g}\nEvidence: {evidence.Evidence}"; } catch { Status.Text = "Availability notes could not be read; original file retained."; } };
    }
    void SaveAvailability(object sender, RoutedEventArgs e)
    {
        if (Weapons.SelectedItem is not Weapon w)
            return;
        if (w.Hash == "")
        {
            Status.Text = "Load the Bungie catalog first so this note belongs to an exact weapon version.";
            return;
        }
        var status = availabilityChoice.SelectedItem?.ToString() ?? "Unknown";
        if (status != "Unknown" && string.IsNullOrWhiteSpace(availabilityEvidence.Text))
        {
            Status.Text = "Add a source or verification note before assigning availability.";
            return;
        }
        try
        {
            AvailabilityStore.Save(w.Hash, new(status, availabilityEvidence.Text, DateTimeOffset.Now));
            RefreshMissing();
            Status.Text = "Availability evidence saved for this weapon version.";
            WeaponSelected(Weapons, new SelectionChangedEventArgs(SelectorEvent(), new object[0], new object[0]));
            WeaponDetail.Text += $"\n\nUser-verified availability: {status}\nEvidence: {availabilityEvidence.Text}\nChecked: {DateTime.Now:g}";
        }
        catch { Status.Text = "Could not save availability note. Existing notes were retained."; }
    }
    static RoutedEvent SelectorEvent() => System.Windows.Controls.Primitives.Selector.SelectionChangedEvent;
}

