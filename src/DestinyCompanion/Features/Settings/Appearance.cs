using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public record AppearancePreferences(int Zoom = 100)
{
    public static int Clamp(int zoom) => Math.Clamp(zoom, 70, 125);
    static string FilePath => Path.Combine(Settings.Folder, "appearance.json");
    public static AppearancePreferences Load()
    {
        try
        {
            return JsonSerializer.Deserialize<AppearancePreferences>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (IOException) { return new(); }
        catch (JsonException) { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this with
        {
            Zoom = Clamp(Zoom)
        }));
        File.Move(FilePath + ".tmp", FilePath, true);
    }
}
public partial class MainWindow
{
    internal void SetInterfaceZoom(int percent)
    {
        var scale = AppearancePreferences.Clamp(percent) / 100d;
        AppLayout.LayoutTransform = new ScaleTransform(scale, scale);
    }
    void SetupAppearance()
    {
        var preferences = AppearancePreferences.Load();
        SetInterfaceZoom(preferences.Zoom);
        var page = Page();
        var body = new StackPanel { MaxWidth = 650, HorizontalAlignment = HorizontalAlignment.Left };
        body.Children.Add(Label("Make it fit your screen", 24));
        body.Children.Add(Label("Interface zoom changes text, buttons, cards and navigation together. Smaller values fit more on screen. Your choice is saved on this PC."));
        var label = Label("Interface zoom", 18);
        body.Children.Add(label);
        var zoom = new Slider { Minimum = 70, Maximum = 125, TickFrequency = 5, IsSnapToTickEnabled = true, Value = AppearancePreferences.Clamp(preferences.Zoom), Width = 320, Margin = new Thickness(0, 12, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetName(zoom, "Interface zoom percentage");
        body.Children.Add(zoom);
        var value = Label($"{zoom.Value:0}%");
        body.Children.Add(value);
        zoom.ValueChanged += (_, _) => { value.Text = $"{zoom.Value:0}%"; SetInterfaceZoom((int)zoom.Value); };
        var actions = new WrapPanel();
        actions.Children.Add(ActionButton("Save appearance", (_, _) => { try { new AppearancePreferences((int)zoom.Value).Save(); Status.Text = "Interface zoom saved."; } catch (IOException) { Status.Text = "Could not save appearance. The preview still applies for this session."; } }));
        actions.Children.Add(ActionButton("Reset to 100%", (_, _) => zoom.Value = 100));
        body.Children.Add(actions);
        body.Children.Add(Label("Try 85% for a compact laptop layout. Changes preview immediately; choose Save appearance to keep them after restarting. You can use the arrow keys while the slider is focused."));
        page.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Tabs.Items.Add(new TabItem { Header = "Appearance", Content = page });
    }
}
