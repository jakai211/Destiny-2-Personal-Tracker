using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
namespace DestinyCompanion;

public sealed partial class Bungie
{
    public async Task<GuardianSnapshot> Guardian()
    {
        var member = await Get("User/GetMembershipsForCurrentUser/", true);
        var a = SelectMembership(member);
        var id = a.GetProperty("membershipId").ToString();
        var type = a.GetProperty("membershipType").GetInt32();
        var profile = await Get($"Destiny2/{type}/Profile/{id}/?components=102,200,201,205,300,301,304,305,310", true);
        var manifest = await Get("Destiny2/Manifest/");
        var paths = manifest.GetProperty("jsonWorldComponentContentPaths").GetProperty("en");
        var definitions = await Task.WhenAll(Definitions(paths, "DestinyInventoryItemDefinition"), Definitions(paths, "DestinyStatDefinition"), Definitions(paths, "DestinyObjectiveDefinition"));
        return GuardianParser.Parse(profile, definitions[0], definitions[1], definitions[2], id, type, a.GetProperty("displayName").GetString() ?? "Guardian");
    }
    public async Task ItemAction(string route, object payload)
    {
        if (s.Expires <= DateTimeOffset.UtcNow || s.Token == "")
            throw new Exception("Reconnect Bungie before changing gear.");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.bungie.net/Platform/Destiny2/Actions/Items/" + route + "/");
        request.Headers.Add("X-API-Key", s.ApiKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new Exception($"Gear action returned HTTP {(int)response.StatusCode}. Refresh before retrying.");
        using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (data.RootElement.GetProperty("ErrorCode").GetInt32() != 1)
            throw new Exception("Bungie declined: " + data.RootElement.GetProperty("ErrorStatus").GetString());
    }
}
