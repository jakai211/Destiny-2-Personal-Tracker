using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
namespace DestinyCompanion;

public static class NetworkChecks
{
    sealed class Handler : HttpMessageHandler
    {
        public string Path = "", Body = ""; public int Calls; public bool Accept = true;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Path = request.RequestUri!.AbsolutePath;
            Body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            return new(HttpStatusCode.OK)
            {
                Content = new StringContent(Accept ? "{\"ErrorCode\":1,\"Response\":0}" : "{\"ErrorCode\":99,\"ErrorStatus\":\"TestDenied\"}", Encoding.UTF8, "application/json")
            };
        }
    }
    public static async Task Run(Action<bool, string> check)
    {
        var handler = new Handler();
        using var http = new HttpClient(handler);
        var s = new Settings { ApiKey = "test-only", Token = "test-only", Expires = DateTimeOffset.UtcNow.AddMinutes(1) };
        var api = new Bungie(s, http);
        await api.ItemAction("SetLockState", new
        {
            state = true,
            itemId = "123",
            characterId = "456",
            membershipType = 3
        });
        using var payload = JsonDocument.Parse(handler.Body);
        check(handler.Path.EndsWith("/Actions/Items/SetLockState/") && payload.RootElement.GetProperty("state").GetBoolean(), "Lock action route and requested state");
        await api.ItemAction("TransferItem", new
        {
            itemReferenceHash = 123u,
            stackSize = 1,
            transferToVault = true,
            itemId = "123",
            characterId = "456",
            membershipType = 3
        });
        using var transfer = JsonDocument.Parse(handler.Body);
        check(transfer.RootElement.GetProperty("transferToVault").GetBoolean() && transfer.RootElement.GetProperty("stackSize").GetInt32() == 1, "Vault transfer payload");
        handler.Accept = false;
        var failed = false;
        try
        {
            await api.ItemAction("EquipItem", new
            {
                itemId = "123",
                characterId = "456",
                membershipType = 3
            });
        }
        catch (Exception e) { failed = e.Message.Contains("TestDenied"); }
        check(failed, "Bungie rejection is not reported as success");
        var calls = handler.Calls;
        s.Expires = DateTimeOffset.UtcNow.AddSeconds(-1);
        failed = false;
        try
        {
            await api.ItemAction("EquipItem", new
            {
            });
        }
        catch { failed = true; }
        check(failed && handler.Calls == calls, "Expired token prevents gear request");
    }
}
