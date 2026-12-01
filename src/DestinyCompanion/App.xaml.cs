using System.Configuration;
using System.Data;
using System.Windows;

namespace DestinyCompanion;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            if (e.Args.Contains("--self-test"))
            {
                Settings.TestFolder = System.IO.Path.GetFullPath(System.IO.Path.Combine(e.Args.Last(), "isolated-profile"));
                Checks.Run(e.Args.Last());
                Shutdown(0);
                return;
            }
            if (e.Args.Contains("--integration-test"))
            {
                try
                {
                    Bungie.ManifestFolderOverride = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(e.Args.Last()))!, "manifest");
                    var api = new Bungie(Settings.Load());
                    var g = await api.Guardian();
                    var p = await api.Progress(g);
                    var v = g.Characters.Count > 0 ? await api.Vendors(g, g.Characters[0].Id) : [];
                    System.IO.File.WriteAllText(e.Args.Last(), $"Read-only live checks passed: {g.Characters.Count} characters, {g.Items.Count} inventory entries, {p.Entries.Count} completion entries, {v.Count} vendor offers. No gear actions performed.");
                    Shutdown(0);
                }
                catch (Exception ex) { System.IO.File.WriteAllText(e.Args.Last(), "Live checks not completed (" + ex.GetType().Name + "): " + (ex is System.Net.Http.HttpRequestException ? "Network request failed" : ex.Message)); Shutdown(1); }
                return;
            }
            if (e.Args.Contains("--api-test"))
            {
                var s = Settings.Load();
                var api = new Bungie(s);
                await api.Get("Destiny2/Manifest/");
                var catalog = await api.Catalog();
                System.IO.File.WriteAllText(e.Args.Last(), $"API key accepted. Manifest downloaded. Weapon versions: {catalog.Count}");
                Shutdown(0);
                return;
            }
            var window = new MainWindow();
            MainWindow = window;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            window.Show();
        }
        catch (Exception ex) { if (e.Args.Length > 0) { System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DestinyCompanion-test-error.txt"), ex.ToString()); Shutdown(1); } else { MessageBox.Show("The app could not start: " + ex.Message, "Destiny Companion"); Shutdown(1); } }
    }
}


