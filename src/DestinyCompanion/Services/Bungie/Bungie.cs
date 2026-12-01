using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace DestinyCompanion;

public class Settings
{
    public string ApiKey { get; set; } = ""; public string ClientId { get; set; } = "55560";
    public string Redirect { get; set; } = "https://localhost:57463/callback";
    public string MembershipId { get; set; } = ""; public int MembershipType
    {
        get; set;
    }
    public string Token { get; set; } = ""; public DateTimeOffset Expires
    {
        get; set;
    }
    internal static string? TestFolder;
    public static string Folder => TestFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DestinyCompanion");
    public static Settings Load()
    {
        var p = Path.Combine(Folder, "settings.bin");
        if (!File.Exists(p))
            return new();
        return JsonSerializer.Deserialize<Settings>(ProtectedData.Unprotect(File.ReadAllBytes(p), null, DataProtectionScope.CurrentUser))!;
    }
    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var p = Path.Combine(Folder, "settings.bin");
        File.WriteAllBytes(p + ".tmp", ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(this), null, DataProtectionScope.CurrentUser));
        File.Move(p + ".tmp", p, true);
    }
}
public sealed partial class Bungie
{
    readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(3) }; readonly Settings s; string? state;
    public Bungie(Settings settings, HttpClient? client = null)
    {
        s = settings;
        if (client != null)
            http = client;
    }
    public async Task<JsonElement> Get(string route, bool auth = false)
    {
        if (string.IsNullOrWhiteSpace(s.ApiKey))
            throw new Exception("Enter your API key in Connection first.");
        if (auth && (s.Expires <= DateTimeOffset.UtcNow || s.Token == ""))
            throw new Exception("Your Bungie session needs reconnecting.");
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://www.bungie.net/Platform/" + route);
        req.Headers.Add("X-API-Key", s.ApiKey);
        if (auth)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
        using var res = await http.SendAsync(req);
        if (!res.IsSuccessStatusCode)
            throw new Exception($"Bungie returned HTTP {(int)res.StatusCode}. Check your key or reconnect.");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.GetProperty("ErrorCode").GetInt32() != 1)
            throw new Exception("Bungie: " + root.GetProperty("ErrorStatus").GetString());
        return root.GetProperty("Response").Clone();
    }
    public string Begin()
    {
        state = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        return $"https://www.bungie.net/en/OAuth/Authorize?client_id={Uri.EscapeDataString(s.ClientId)}&response_type=code&state={state}&redirect_uri={Uri.EscapeDataString(s.Redirect)}";
    }
    public static string ValidateCallback(string input, string redirect, string expected)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri) || !Uri.TryCreate(redirect, UriKind.Absolute, out var target) || uri.GetLeftPart(UriPartial.Path) != target.GetLeftPart(UriPartial.Path))
            throw new Exception("That address does not match the configured callback.");
        var q = new Dictionary<string, string>();
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (!q.TryAdd(Uri.UnescapeDataString(kv[0]), kv.Length == 2 ? Uri.UnescapeDataString(kv[1]) : ""))
                throw new Exception("Duplicate callback parameter.");
        }
        if (!q.TryGetValue("state", out var got) || got != expected || string.IsNullOrEmpty(expected))
            throw new Exception("Sign-in state mismatch. Start Connect again.");
        if (q.ContainsKey("error"))
            throw new Exception("Bungie authorization was declined.");
        if (!q.TryGetValue("code", out var code) || code.Length == 0)
            throw new Exception("No authorization code in this address.");
        return code;
    }
    public async Task Complete(string callback)
    {
        var code = ValidateCallback(callback, s.Redirect, state ?? "");
        state = null;
        using var res = await http.PostAsync("https://www.bungie.net/Platform/App/OAuth/token/", new FormUrlEncodedContent(new Dictionary<string, string> { { "grant_type", "authorization_code" }, { "client_id", s.ClientId }, { "code", code }, { "redirect_uri", s.Redirect } }));
        if (!res.IsSuccessStatusCode)
            throw new Exception("Token exchange failed. Check Public client and exact redirect URL, then connect again.");
        using var d = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        s.Token = d.RootElement.GetProperty("access_token").GetString()!;
        s.Expires = DateTimeOffset.UtcNow.AddSeconds(d.RootElement.GetProperty("expires_in").GetInt32());
        s.Save();
    }
    public async Task<List<Weapon>> Catalog()
    {
        var manifest = await Get("Destiny2/Manifest/");
        var paths = manifest.GetProperty("jsonWorldComponentContentPaths").GetProperty("en");
        var path = paths.GetProperty("DestinyInventoryItemDefinition").GetString()!;
        using var doc = JsonDocument.Parse(await http.GetStringAsync("https://www.bungie.net" + path));
        var result = new List<Weapon>();
        var collectibleDefinitions = await Definitions(paths, "DestinyCollectibleDefinition");
        var seasons = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data/watermark-to-season.json")))!;
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            var v = prop.Value;
            if (!v.TryGetProperty("itemType", out var type) || type.GetInt32() != 3)
                continue;
            if (v.TryGetProperty("redacted", out var red) && red.GetBoolean())
                continue;
            var name = v.GetProperty("displayProperties").GetProperty("name").GetString() ?? "";
            if (name == "")
                continue;
            var season = v.TryGetProperty("iconWatermark", out var watermark) ? seasons.GetValueOrDefault(watermark.GetString() ?? "") : 0;
            if (v.TryGetProperty("quality", out var quality) && quality.ValueKind == JsonValueKind.Object && quality.TryGetProperty("displayVersionWatermarkIcons", out var icons))
            foreach (var icon in icons.EnumerateArray())
                season = Math.Max(season, seasons.GetValueOrDefault(icon.GetString() ?? ""));
            result.Add(new()
            {
                Id = "bungie:" + prop.Name,
                Hash = prop.Name,
                Name = name,
                Season = season,
                ManifestIndex = v.TryGetProperty("index", out var ix) ? ix.GetInt32() : 0,
                Category = v.GetProperty("itemTypeDisplayName").GetString() ?? "Weapon",
                Collectible = v.TryGetProperty("collectibleHash", out var ch) ? ch.ToString() : "",
                Reference = "Bungie manifest / " + prop.Name,
                Notes = "No spreadsheet recommendation mapped to this exact version."
            });
        }
        foreach (var weapon in result)
            weapon.Source = GuardianParser.Text(GuardianParser.At(collectibleDefinitions, weapon.Collectible, "sourceString"), "Source not supplied by Bungie");
        return result;
    }
    public async Task<string> Sync(List<Weapon> catalog)
    {
        var member = await Get("User/GetMembershipsForCurrentUser/", true);
        var a = SelectMembership(member);
        var profile = await Get($"Destiny2/{a.GetProperty("membershipType")}/Profile/{a.GetProperty("membershipId")}/?components=102,201,205,800", true);
        var owned = new HashSet<string>();
        var states = new Dictionary<string, List<int>>();
        void Inventory(JsonElement e)
        {
            if (e.TryGetProperty("items", out var items))
            foreach (var item in items.EnumerateArray())
                owned.Add(item.GetProperty("itemHash").ToString());
        }
        void Collect(JsonElement e)
        {
            if (e.TryGetProperty("collectibles", out var all))
            foreach (var c in all.EnumerateObject())
            {
                if (!states.ContainsKey(c.Name))
                    states[c.Name] = [];
                states[c.Name].Add(c.Value.GetProperty("state").GetInt32());
            }
        }
        if (profile.TryGetProperty("profileInventory", out var pi) && pi.TryGetProperty("data", out var pd))
            Inventory(pd);
        foreach (var field in new[] { "characterInventories", "characterEquipment" })
        if (profile.TryGetProperty(field, out var ci) && ci.TryGetProperty("data", out var cd))
        foreach (var c in cd.EnumerateObject())
            Inventory(c.Value);
        if (profile.TryGetProperty("profileCollectibles", out var pc) && pc.TryGetProperty("data", out var pcd))
            Collect(pcd);
        if (profile.TryGetProperty("characterCollectibles", out var cc) && cc.TryGetProperty("data", out var ccd))
        foreach (var c in ccd.EnumerateObject())
            Collect(c.Value);
        foreach (var w in catalog)
            w.Collection = Library.CollectionStatus(states.GetValueOrDefault(w.Collectible) ?? [], owned.Contains(w.Hash));
        return $"Synced {a.GetProperty("displayName").GetString()} at {DateTime.Now:t}. Unknown means Bungie did not supply usable collection data.";
    }
}
