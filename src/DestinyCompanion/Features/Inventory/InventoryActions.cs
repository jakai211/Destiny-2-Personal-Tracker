using System.Windows;
namespace DestinyCompanion;

public partial class MainWindow
{
    Gear? TransferReplacement(Gear item) => guardian?.Items.Where(g => g.InstanceId != "" && g.CharacterId == item.CharacterId && g.Bucket == item.Bucket && !g.Equipped && !g.Exotic && g.CanEquip == true && !g.Location.Contains("Postmaster")).OrderByDescending(PowerMath.Value).FirstOrDefault();
    void CheckFreshGear()
    {
        if (guardian == null || actionsNeedRefresh || DateTimeOffset.Now - guardian.SyncedAt > TimeSpan.FromMinutes(5))
            throw new Exception("Refresh Guardian before changing gear.");
    }
    async Task MoveInventoryItem(Gear item, string target)
    {
        if (guardian == null || item.InstanceId == "" || item.Location.Contains("Postmaster"))
            throw new Exception("Collect Postmaster items in game first.");
        if (item.CharacterId == target)
            return;
        if (!PowerMath.TransferPermittedAfterUnequip(item))
            throw new Exception(item.Name + " cannot be transferred according to Bungie.");
        var character = guardian.Characters.FirstOrDefault(c => c.Id == target);
        if (target != "" && character == null)
            throw new Exception("Destination character is unavailable.");
        if (character != null && !PowerMath.Compatible(item, character))
            throw new Exception("This armor belongs to a different class.");
        if (target != "" && guardian.Items.Count(g => g.CharacterId == target && g.Bucket == item.Bucket && !g.Location.Contains("Postmaster")) >= 10)
            throw new Exception("The destination slot is full. Move an item to the vault first.");
        if (item.Equipped)
        {
            var replacement = TransferReplacement(item) ?? throw new Exception("No safe unequipped replacement is available on the source character. Unequip " + item.Name + " first.");
            await SubmitAction("EquipItem", new
            {
                itemId = replacement.InstanceId,
                characterId = item.CharacterId,
                membershipType = guardian.MembershipType
            });
            replacement.Equipped = true;
            item.Equipped = false;
        }
        if (item.CharacterId != "")
        {
            await SubmitAction("TransferItem", new
            {
                itemReferenceHash = uint.Parse(item.Hash),
                stackSize = 1,
                transferToVault = true,
                itemId = item.InstanceId,
                characterId = item.CharacterId,
                membershipType = guardian.MembershipType
            });
            item.CharacterId = "";
            item.Location = "Vault";
        }
        if (target != "")
        {
            await SubmitAction("TransferItem", new
            {
                itemReferenceHash = uint.Parse(item.Hash),
                stackSize = 1,
                transferToVault = false,
                itemId = item.InstanceId,
                characterId = target,
                membershipType = guardian.MembershipType
            });
            item.CharacterId = target;
            item.Location = character!.Class;
        }
    }
    async Task RefreshAfterFailure(Exception error)
    {
        try
        {
            await LoadGuardian();
        }
        catch { actionsNeedRefresh = true; }
        throw new Exception(error.Message + " Completed steps are not rolled back. Check the refreshed inventory before retrying.");
    }
    async void DropInventoryItem(Gear item, string target) => await Run(async () => { CheckFreshGear(); try { await MoveInventoryItem(item, target); await FinishAction(); } catch (Exception ex) { await RefreshAfterFailure(ex); } });
    async void EquipStrongest(GuardianCharacter character) => await Run(async () =>
    {
        await LoadGuardian();
        var selectedCharacter = guardian!.Characters.First(c => c.Id == character.Id);
        var eligible = guardian.Items.Where(g => g.CharacterId == character.Id || PowerMath.TransferPermittedAfterUnequip(g) && (!g.Equipped || TransferReplacement(g) != null));
        var set = PowerMath.Best(eligible, selectedCharacter);
        if (set.Count != 8)
            throw new Exception("No complete safely transferable eight-slot set is available. Refresh or collect/unequip missing pieces first.");
        foreach (var item in set.Where(g => g.CharacterId != character.Id))
        if (guardian.Items.Count(g => g.CharacterId == character.Id && g.Bucket == item.Bucket && !g.Location.Contains("Postmaster")) >= 10)
            throw new Exception("Make room in " + PowerMath.Slots.Single(s => s.Hash == item.Bucket).Name + " before equipping this set.");
        var description = $"Equip highest safely available gear Power on {character.Class}?\n\nGear average: {PowerMath.Average(set):0.000}\n\n" + string.Join("\n", set.Select(g => $"{g.Name} • {g.Power} • {g.Location}")) + "\n\nItems may move through the vault. Equipped items on other characters use a non-exotic replacement first. This maximizes Power, not damage or armor stats.";
        if (MessageBox.Show(this, description, "Review highest-Power set", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            Status.Text = "Highest-Power action cancelled.";
            return;
        }
        CheckFreshGear();
        try
        {
            foreach (var item in set)
                await MoveInventoryItem(item, character.Id);
            foreach (var item in set.OrderBy(g => g.Exotic))
            {
                if (item.Equipped)
                    continue;
                await SubmitAction("EquipItem", new
                {
                    itemId = item.InstanceId,
                    characterId = character.Id,
                    membershipType = guardian.MembershipType
                });
                foreach (var old in guardian.Items.Where(g => g.CharacterId == character.Id && g.Bucket == item.Bucket))
                    old.Equipped = false;
                item.Equipped = true;
            }
            await FinishAction();
        }
        catch (Exception ex) { await RefreshAfterFailure(ex); }
    });
}
