namespace DestinyCompanion;

public record PowerSlot(string Hash, string Name);
public static class PowerMath
{
    public static readonly PowerSlot[] Slots = [new("1498876634", "Kinetic / slot 1"), new("2465295065", "Energy / slot 2"), new("953998645", "Power weapon"), new("3448274439", "Helmet"), new("3551918588", "Arms"), new("14239492", "Chest"), new("20886954", "Legs"), new("1585787867", "Class item")];
    public static bool TransferPermittedAfterUnequip(Gear item) => (item.TransferStatus & ~(item.Equipped ? 1 : 0)) == 0;
    public static int Value(Gear item) => int.TryParse(item.Power, out var value) && value >= 0 ? value : -1;
    public static int Class(GuardianCharacter character) => character.Class switch { "Titan" => 0, "Hunter" => 1, "Warlock" => 2, _ => -1 };
    public static bool Compatible(Gear item, GuardianCharacter character) => item.ItemType == 3 || (item.ItemType == 2 && (item.ClassType == Class(character) || item.ClassType == 3));
    public static List<Gear> Best(IEnumerable<Gear> source, GuardianCharacter character, bool constrainExotics = true)
    {
        var items = source.Where(g => Value(g) >= 0 && Compatible(g, character) && !g.Location.Contains("Postmaster")).ToList();
        var states = new Dictionary<(int, int), (int Sum, int Local, List<Gear> Items)> { { (0, 0), (0, 0, []) } };
        foreach (var slot in Slots)
        {
            var next = new Dictionary<(int, int), (int Sum, int Local, List<Gear> Items)>();
            foreach (var state in states)
            foreach (var item in items.Where(i => i.Bucket == slot.Hash))
            {
                var key = (state.Key.Item1 + (item.Exotic && item.ItemType == 3 ? 1 : 0), state.Key.Item2 + (item.Exotic && item.ItemType == 2 ? 1 : 0));
                if (constrainExotics && (key.Item1 > 1 || key.Item2 > 1))
                    continue;
                var sum = state.Value.Sum + Value(item);
                var local = state.Value.Local + (item.CharacterId == character.Id ? (item.Equipped ? 2 : 1) : 0);
                if (!next.TryGetValue(key, out var best) || sum > best.Sum || (sum == best.Sum && local > best.Local))
                    next[key] = (sum, local, state.Value.Items.Append(item).ToList());
            }
            states = next;
            if (states.Count == 0)
                return [];
        }
        return states.Values.OrderByDescending(s => s.Sum).ThenByDescending(s => s.Local).First().Items;
    }
    public static decimal? Average(IEnumerable<Gear> items)
    {
        var list = items.ToList();
        return list.Count == 8 && Slots.All(s => list.Count(g => g.Bucket == s.Hash && Value(g) >= 0) == 1) ? list.Sum(Value) / 8m : null;
    }
    public static int PointsToNext(IEnumerable<Gear> items)
    {
        var average = Average(items) ?? throw new InvalidOperationException("Eight known power slots are required.");
        return (int)((Math.Floor(average) + 1) * 8 - items.Sum(Value));
    }
}
public partial class Gear
{
    public bool? CanEquip
    {
        get; set;
    }
}
