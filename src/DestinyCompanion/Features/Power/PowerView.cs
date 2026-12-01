using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public partial class MainWindow
{
    readonly StackPanel powerBody = new(); readonly ComboBox powerCharacter = new() { MinWidth = 160 }; bool powerReady;
    void SetupPower()
    {
        var page = Page();
        var head = new StackPanel();
        head.Children.Add(Label("Power intelligence", 28));
        var controls = new WrapPanel();
        controls.Children.Add(powerCharacter);
        controls.Children.Add(ActionButton("Refresh gear", RefreshGuardian));
        controls.Children.Add(ActionButton("Equip highest Power", (_, _) => { if (powerCharacter.SelectedItem is GuardianCharacter c) EquipStrongest(c); }));
        head.Children.Add(controls);
        head.Children.Add(Label("Exact arithmetic from eight reported item Power values. Character Power is shown separately. This is not a prediction of drop Power, seasonal caps or Fireteam Power."));
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        page.Children.Add(new ScrollViewer { Content = powerBody, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        powerCharacter.SelectionChanged += (_, _) => RenderPower();
        Tabs.Items.Add(new TabItem { Header = "Power", Content = page });
        powerReady = true;
        UpdatePower();
    }
    void UpdatePower()
    {
        if (!powerReady)
            return;
        var id = (powerCharacter.SelectedItem as GuardianCharacter)?.Id;
        powerCharacter.ItemsSource = guardian?.Characters;
        powerCharacter.SelectedItem = guardian?.Characters.FirstOrDefault(c => c.Id == id) ?? guardian?.Characters.FirstOrDefault();
        RenderPower();
    }
    void RenderPower()
    {
        powerBody.Children.Clear();
        if (guardian == null || powerCharacter.SelectedItem is not GuardianCharacter character)
        {
            powerBody.Children.Add(Label("Refresh Guardian to calculate Power from your gear."));
            return;
        }
        var equipped = guardian.Items.Where(g => g.CharacterId == character.Id && g.Equipped && PowerMath.Slots.Any(s => s.Hash == g.Bucket)).ToList();
        var best = PowerMath.Best(guardian.Items, character);
        var metrics = new WrapPanel();
        void Metric(string name, string value)
        {
            var card = IntelPanel(name, value, "#8CD9DB");
            card.Width = 230;
            metrics.Children.Add(card);
        }
        Metric("Equipped gear average", PowerMath.Average(equipped)?.ToString("0.000") ?? "Incomplete data");
        Metric("Best compatible gear average", PowerMath.Average(best)?.ToString("0.000") ?? "Incomplete data");
        Metric("Bungie character Power", character.Power.ToString());
        powerBody.Children.Add(metrics);
        powerBody.Children.Add(Label($"Snapshot {guardian.SyncedAt.LocalDateTime:g}. Best gear uses all known owned locations, excludes Postmaster and respects one exotic weapon plus one exotic armor piece. Some items may require transfers or be blocked from equipping."));
        if (best.Count != 8)
        {
            powerBody.Children.Add(Label("Eight compatible slots with known Power are required. Refresh to populate item metadata."));
            return;
        }
        var average = PowerMath.Average(best)!.Value;
        var gap = PowerMath.PointsToNext(best);
        powerBody.Children.Add(IntelHero("Next whole gear average", $"{average:0.000} → {Math.Floor(average) + 1:0}", $"You need {gap} total item-Power points across the eight slots. One point on any slot adds 0.125 to this gear average."));
        foreach (var slot in PowerMath.Slots)
        {
            var item = best.Single(g => g.Bucket == slot.Hash);
            var current = equipped.FirstOrDefault(g => g.Bucket == slot.Hash);
            var delta = PowerMath.Value(item) - (current == null ? -1 : PowerMath.Value(current));
            var text = $"Best owned: {item.Name} • {item.Power} • {item.Location}\nEquipped: {(current == null ? "Unknown" : current.Name + " • " + current.Power)}\n" + (current != null && delta > 0 ? $"Available upgrade: +{delta} in this slot\n" : "") + $"If this were your only upgrade, a {PowerMath.Value(item) + gap}-Power replacement in this slot would reach the next whole average (+{gap}).\nReplacement must remain class-compatible and satisfy exotic limits; this is a threshold, not a guaranteed obtainable drop.";
            powerBody.Children.Add(InformationCard(slot.Name, text, item.IconPath, PowerMath.Value(item) < average ? "Below your best average" : "At or above your best average"));
        }
    }
}
