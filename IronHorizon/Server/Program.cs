using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using IronHorizon.Server;
using IronHorizon.Server.Models;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://0.0.0.0:8080");
builder.Services.AddCors(options => options.AddPolicy("AnyOrigin", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors("AnyOrigin");
app.UseWebSockets();

string signingKey = Environment.GetEnvironmentVariable("IH_SERVER_SIGNING_KEY") ?? "replace-with-secret-on-server";
string publicEndpoint = Environment.GetEnvironmentVariable("IH_PUBLIC_ENDPOINT") ?? "";
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

var matches = new AuthoritativeMatchServer();
var validator = new RewardValidator(signingKey, matches);
var matchmaking = new MatchmakingService(matches, publicEndpoint);
var store = new StoreService(validator);

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "IronHorizon.Server", slots = MatchmakingService.SlotsPerMatch }));

app.MapPost("/api/matchmaking/join", async (HttpContext ctx) =>
{
    try
    {
        var req = await JsonSerializer.DeserializeAsync<JoinMatchRequest>(ctx.Request.Body, json);
        return Results.Json(matchmaking.Join(req), json);
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapGet("/api/matchmaking/ticket/{ticketId}", (string ticketId) =>
{
    var ticket = matchmaking.GetTicket(ticketId);
    return ticket == null ? Results.NotFound() : Results.Json(ticket, json);
});

app.MapPost("/api/matchmaking/cancel", async (HttpContext ctx) =>
{
    var req = await JsonSerializer.DeserializeAsync<CancelTicketRequest>(ctx.Request.Body, json);
    return Results.Ok(new { cancelled = matchmaking.Cancel(req?.ticketId ?? "") });
});

app.MapPost("/api/match/command", async (HttpContext ctx) =>
{
    try
    {
        var cmd = await JsonSerializer.DeserializeAsync<PlayerCommand>(ctx.Request.Body, json);
        return Results.Json(matches.HandleCommand(cmd), json);
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapGet("/api/match/state", (string matchId) =>
{
    var snap = matches.GetSnapshot(matchId);
    return snap == null ? Results.NotFound() : Results.Json(snap, json);
});

app.MapPost("/api/rewards/validate", async (HttpContext ctx) =>
{
    try
    {
        var body = await JsonSerializer.DeserializeAsync<RewardRequestBody>(ctx.Request.Body, json);
        var (ok, message, receipt) = validator.Validate(body);
        return ok ? Results.Json(receipt, json) : Results.BadRequest(new { error = message });
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/store/purchase", async (HttpContext ctx) =>
{
    try
    {
        var req = await JsonSerializer.DeserializeAsync<StorePurchaseRequest>(ctx.Request.Body, json);
        var (ok, message, ledger) = store.Purchase(req);
        if (!ok) return Results.BadRequest(new { error = message });
        return Results.Json(new
        {
            purchased = true,
            coins = ledger.coins,
            diamonds = ledger.diamonds,
            xp = ledger.xp,
            level = ledger.level,
            unlockedCosmetics = ledger.unlockedCosmetics
        }, json);
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapGet("/api/profile/sync", (string playerId) =>
{
    if (string.IsNullOrWhiteSpace(playerId)) return Results.BadRequest(new { error = "playerId required" });
    var ledger = validator.GetLedger(playerId);
    lock (ledger)
    {
        return Results.Json(new
        {
            playerId = ledger.playerId,
            coins = ledger.coins,
            diamonds = ledger.diamonds,
            xp = ledger.xp,
            level = ledger.level,
            unlockedCosmetics = ledger.unlockedCosmetics
        }, json);
    }
});

// WebSocket 20Hz authoritative snapshot stream (/ws/match?matchId=...&playerId=...)
app.MapGet("/ws/match", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = 400;
        return;
    }
    string matchId = ctx.Request.Query["matchId"].ToString();
    using WebSocket ws = await ctx.WebSockets.AcceptWebSocketAsync();
    byte[] buffer = new byte[1024];
    try
    {
        while (ws.State == WebSocketState.Open)
        {
            var snapshot = matches.GetSnapshot(matchId);
            if (snapshot != null)
            {
                string payload = JsonSerializer.Serialize(snapshot, json);
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
            try { await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token); }
            catch (OperationCanceledException) { }
        }
    }
    catch (WebSocketException) { }
});

Console.WriteLine("[IronHorizon.Server] Authoritative server listening. Signing key configured: " +
                  (signingKey != "replace-with-secret-on-server"));
app.Run();
