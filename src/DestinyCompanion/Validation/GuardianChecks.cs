using System.Text.Json;
namespace DestinyCompanion;

public static class GuardianChecks
{
    public static GuardianSnapshot Run(Action<bool, string> check)
    {
        using var p = JsonDocument.Parse("""
  {"characters":{"data":{"h":{"classType":1,"light":2000,"minutesPlayedTotal":"125"},"w":{"classType":2,"light":1990}}},
   "profileInventory":{"data":{"items":[{"itemHash":10,"itemInstanceId":"vault-item","lockable":true,"state":1,"transferStatus":0}]}},
   "characterEquipment":{"data":{"h":{"items":[{"itemHash":10,"itemInstanceId":"equipped-item","state":0}]}}},
   "characterInventories":{"data":{"h":{"items":[{"itemHash":20,"itemInstanceId":"quest-item"},{"itemHash":10,"itemInstanceId":"postmaster-item","location":4}]}}},
   "itemComponents":{"instances":{"data":{"vault-item":{"primaryStat":{"value":2000}}}},
    "sockets":{"data":{"vault-item":{"sockets":[{"plugHash":30,"isEnabled":true},{"plugHash":31,"isEnabled":false}]}}},
    "reusablePlugs":{"data":{"vault-item":{"plugs":{"0":[{"plugItemHash":32,"canInsert":true,"enabled":true}]}}}},
    "stats":{"data":{"vault-item":{"stats":{"40":{"value":77}}}}},
    "objectives":{"data":{"quest-item":{"objectives":[{"objectiveHash":50,"progress":3,"completionValue":10,"complete":false}]}}}}}
  """);
        using var d = JsonDocument.Parse("""
  {"10":{"itemType":3,"itemTypeDisplayName":"Auto Rifle","displayProperties":{"name":"Test rifle","description":"Test gear"}},"20":{"itemType":12,"displayProperties":{"name":"Test quest"}},"30":{"displayProperties":{"name":"Perk active","description":"effect"}},"31":{"displayProperties":{"name":"Perk inactive"}},"32":{"displayProperties":{"name":"Alternate perk","description":"Alternate effect"}}}
  """);
        using var st = JsonDocument.Parse("""{"40":{"displayProperties":{"name":"Range"}}}""");
        using var ob = JsonDocument.Parse("""{"50":{"progressDescription":"Defeat enemies"}}""");
        var snapshot = GuardianParser.Parse(p.RootElement, d.RootElement, st.RootElement, ob.RootElement, "test-member", 3, "Test Guardian");
        check(snapshot.Characters[0].Class == "Hunter", "Hunter displayed first");
        check(snapshot.Characters[0].Playtime == "2h 5m", "String playtime minutes converted correctly");
        check(snapshot.Characters[1].Playtime == "Unavailable", "Missing playtime is not zero");
        check(snapshot.Items.Count == 4, "Preserve separate item instances and quests");
        var gear = snapshot.Items.Single(g => g.InstanceId == "vault-item");
        check(gear.Location == "Vault" && gear.Locked, "Vault location and lock bit");
        check(gear.SocketOptions.Any(o => o.Name == "Alternate perk" && o.Socket == 0 && o.CanInsert && !o.Inserted), "Reusable plug socket and insertion state preserved");
        check(gear.Power == "2000" && gear.Stats == "Range: 77", "Instance power and named stats");
        check(gear.Perks.Contains("Perk inactive (inactive)"), "Inactive socket marked");
        check(snapshot.Items.Single(g => g.InstanceId == "equipped-item").Equipped, "Equipped location recognized");
        check(snapshot.Items.Single(g => g.InstanceId == "postmaster-item").Location.Contains("Postmaster"), "Postmaster separated from inventory");
        check(snapshot.Items.Single(g => g.InstanceId == "quest-item").Objectives == "Defeat enemies: 3 / 10", "Quest progress uses objective definition");
        check(ProgressRules.Mode("Complete the dungeon solo.") == "Solo", "Explicit solo classification");
        check(ProgressRules.Mode("Complete as a fireteam of clanmates.") == "Co-op", "Explicit co-op classification");
        check(ProgressRules.Mode("Complete a raid.") == "Unclassified", "No inferred mode from activity name");
        check(!ProgressRules.VisibleRecord(16) && !ProgressRules.VisibleRecord(8), "Hidden and obscured records omitted");
        check(ProgressRules.RecordState(0) == "Complete; claim reward" && ProgressRules.RecordState(1) == "Redeemed" && ProgressRules.RecordState(4) == "Incomplete", "Triumph completion and redemption distinct");
        using var empty = JsonDocument.Parse("{}");
        var absent = GuardianParser.Parse(empty.RootElement, d.RootElement, st.RootElement, ob.RootElement, "test", 3, "Test");
        check(absent.Items.Count == 0 && absent.Warnings.Count > 0, "Missing inventory components report warnings");
        return snapshot;
    }
}
