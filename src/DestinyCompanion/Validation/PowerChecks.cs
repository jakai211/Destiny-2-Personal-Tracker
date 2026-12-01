namespace DestinyCompanion;

public static class PowerChecks
{
    public static GuardianSnapshot Fixture()
    {
        var chars = new List<GuardianCharacter> { new("h", "Hunter", 200, 6000), new("t", "Titan", 199, 2000), new("w", "Warlock", 198, 1000) };
        var items = new List<Gear>();
        foreach (var c in chars)
        for (int i = 0; i < 8; i++)
            items.Add(new()
            {
                InstanceId = c.Id + i,
                Hash = "123",
                Name = i < 3 ? new[] { "Fatebringer", "Forbearance", "Gjallarhorn" }[i] : new[] { "Celestial Nighthawk", "Liar's Handshake", "Gyrfalcon's Hauberk", "Orpheus Rig", "Relativism" }[i - 3],
                ItemType = i < 3 ? 3 : 2,
                ClassType = PowerMath.Class(c),
                Bucket = PowerMath.Slots[i].Hash,
                CharacterId = c.Id,
                Location = c.Class,
                Equipped = true,
                CanEquip = true,
                Power = (i == 0 ? 201 : 200).ToString(),
                TransferStatus = 1
            });
        items.Add(new()
        {
            InstanceId = "v1",
            Hash = "123",
            Name = "Fatebringer",
            ItemType = 3,
            Bucket = PowerMath.Slots[0].Hash,
            Location = "Vault",
            Power = "205",
            CanEquip = true
        });
        return new("fixture", 3, "Preview fixture", DateTimeOffset.Now, chars, items, []);
    }
    public static void Run(Action<bool, string> check)
    {
        var fixture = Fixture();
        var c = fixture.Characters[0];
        var equipped = fixture.Items.Where(g => g.CharacterId == c.Id).ToList();
        check(PowerMath.Average(equipped) == 200.125m && PowerMath.PointsToNext(equipped) == 7, "Fractional Power and next whole threshold");
        check(PowerMath.Average(equipped.Take(7)) == null, "Incomplete Power data has no fabricated average");
        check(PowerMath.Average(equipped.Append(equipped[0])) == null, "Duplicate slots rejected");
        var best = PowerMath.Best(fixture.Items, c);
        check(PowerMath.Average(best) == 200.625m && best[0].InstanceId == "v1", "Vault upgrade included in highest Power set");
        check(best.Where(g => g.ItemType == 2).All(g => g.ClassType == 1), "Other class armor excluded");
        check(best.Skip(1).All(g => g.CharacterId == "h"), "Equal Power prefers equipped target items");
        fixture.Items.Add(new()
        {
            InstanceId = "post",
            ItemType = 3,
            Bucket = PowerMath.Slots[0].Hash,
            Power = "999",
            Location = "Hunter / Postmaster"
        });
        check(PowerMath.Best(fixture.Items, c)[0].InstanceId == "v1", "Postmaster excluded from usable Power");
        fixture.Items.Add(new()
        {
            InstanceId = "x1",
            ItemType = 3,
            Bucket = PowerMath.Slots[0].Hash,
            Power = "210",
            Exotic = true
        });
        fixture.Items.Add(new()
        {
            InstanceId = "x2",
            ItemType = 3,
            Bucket = PowerMath.Slots[1].Hash,
            Power = "212",
            Exotic = true
        });
        best = PowerMath.Best(fixture.Items, c);
        check(best.Count(g => g.Exotic) == 1 && best.Any(g => g.InstanceId == "x2"), "Global Power optimizer respects exotic weapon limit");
        check(PowerMath.TransferPermittedAfterUnequip(new()
        {
            Equipped = true,
            TransferStatus = 1
        }), "Equipped transfer flag can be resolved by replacement");
        check(!PowerMath.TransferPermittedAfterUnequip(new()
        {
            Equipped = true,
            TransferStatus = 3
        }) && !PowerMath.TransferPermittedAfterUnequip(new()
        {
            TransferStatus = 4
        }), "Other transfer restrictions remain enforced");
    }
}
