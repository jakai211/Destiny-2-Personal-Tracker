using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
namespace DestinyCompanion;

public record DestinyAccount(string Id, int Type, string Name)
{
    public override string ToString() => Name + " • " + (Type switch { 1 => "Xbox", 2 => "PlayStation", 3 => "Steam", 5 => "Stadia", 6 => "Epic", _ => "Platform " + Type });
}
public sealed partial class Bungie
{
    internal static List<JsonElement> ActiveMemberships(JsonElement member)
    {
        var all = member.GetProperty("destinyMemberships").EnumerateArray().ToList();
        var active = all.Where(m => m.TryGetProperty("crossSaveOverride", out var c) && c.GetInt32() != 0 && c.GetInt32() == m.GetProperty("membershipType").GetInt32()).ToList();
        return active.Count > 0 ? active : all;
    }
    internal JsonElement SelectMembership(JsonElement member)
    {
        var active = ActiveMemberships(member);
        if (s.MembershipId != "")
        {
            var found = active.Where(a => a.GetProperty("membershipId").ToString() == s.MembershipId && a.GetProperty("membershipType").GetInt32() == s.MembershipType).ToList();
            if (found.Count == 1)
                return found[0];
            throw new Exception("The saved Destiny account is not available. Choose an account in Connection.");
        }
        if (active.Count != 1)
            throw new Exception("Choose a Destiny account in Connection before syncing.");
        return active[0];
    }
    public async Task<List<DestinyAccount>> Accounts()
    {
        var member = await Get("User/GetMembershipsForCurrentUser/", true);
        return ActiveMemberships(member).Select(a => new DestinyAccount(a.GetProperty("membershipId").ToString(), a.GetProperty("membershipType").GetInt32(), a.GetProperty("displayName").GetString() ?? "Guardian")).ToList();
    }
}
public partial class MainWindow
{
    readonly ComboBox accountChoice = new() { MinWidth = 250 };
    void SetupAccounts()
    {
        if (ClientId.Parent is not StackPanel panel)
            return;
        panel.Children.Add(Label("Destiny account", 20));
        panel.Children.Add(Label("Use the active cross-save account, or choose between separate platform accounts when more than one is available."));
        panel.Children.Add(ActionButton("Load connected accounts", LoadAccounts));
        panel.Children.Add(accountChoice);
        panel.Children.Add(ActionButton("Use selected account", UseAccount));
    }
    async void LoadAccounts(object sender, RoutedEventArgs e) => await Run(async () => { var accounts = await api.Accounts(); accountChoice.ItemsSource = accounts; accountChoice.SelectedItem = accounts.FirstOrDefault(a => a.Id == settings.MembershipId && a.Type == settings.MembershipType) ?? accounts.FirstOrDefault(); Status.Text = "Connected accounts loaded."; });
    void UseAccount(object sender, RoutedEventArgs e)
    {
        if (accountChoice.SelectedItem is not DestinyAccount account)
        {
            Status.Text = "Load and select an account first.";
            return;
        }
        try
        {
            settings.MembershipId = account.Id;
            settings.MembershipType = account.Type;
            settings.Save();
            CollectionCache.Clear();
            ResetGuardian();
            lastSync = null;
            foreach (var weapon in library.Concat(catalog))
                weapon.Collection = "Not synced";
            Refresh();
            UpdateOverview();
            Status.Text = "Account selected. Refresh Guardian and sync collection for this account.";
        }
        catch (Exception ex) { Status.Text = "Could not switch accounts: " + ex.Message; }
    }
}
