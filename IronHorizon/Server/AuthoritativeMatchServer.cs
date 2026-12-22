using System.Collections.Concurrent;
using System.Diagnostics;
using IronHorizon.Server.Models;

namespace IronHorizon.Server;

public class PlayerState
{
    public string Id;
    public string Name;
    public bool IsBot;
    public float X, Y, Z, Yaw;
    public long LastSeq;
    public long LastCommandMs;
    public float Health = 100f;
    public int Kills;
    public float DamageDealt;
    public bool Alive = true;
    public int WeaponId;
    public Vector2 BotTarget;
    public DateTime BotNextMove;
}

public class MatchState
{
    public string MatchId;
    public int MapId;
    public DateTime StartedAt;
    public ConcurrentDictionary<string, PlayerState> Players = new();
    public float ZoneX, ZoneZ, ZoneRadius;
    public int Phase;
    public int Tick;
    public bool Finished;
    public List<string> Events = new();
}

/// <summary>Authoritative 20Hz simulation: movement validation, safe zone, AI filling and snapshots.</summary>
public class AuthoritativeMatchServer
{
    private readonly ConcurrentDictionary<string, MatchState> _matches = new();
    private readonly Random _rng = new();

    public string CreateMatch(int mapId, (string id, string name)[] humans, int totalSlots)
    {
        string matchId = Guid.NewGuid().ToString("N");
        MatchState state = new MatchState
        {
            MatchId = matchId,
            MapId = mapId,
            StartedAt = DateTime.UtcNow,
            ZoneRadius = 480f
        };
        foreach ((string id, string name) in humans)
        {
            float a = (float)(_rng.NextDouble() * Math.PI * 2);
            state.Players[id] = new PlayerState
            {
                Id = id, Name = name, IsBot = false,
                X = (float)(Math.Cos(a) * 180), Z = (float)(Math.Sin(a) * 180), Y = 2f
            };
        }
        int bots = Math.Max(0, totalSlots - humans.Length);
        for (int i = 0; i < bots; i++)
        {
            string id = $"AI-{i:00}";
            float a = (float)(_rng.NextDouble() * Math.PI * 2);
            float r = (float)(_rng.NextDouble() * 380);
            state.Players[id] = new PlayerState
            {
                Id = id, Name = "Bot_" + i, IsBot = true,
                X = (float)(Math.Cos(a) * r), Z = (float)(Math.Sin(a) * r), Y = 2f,
                BotNextMove = DateTime.UtcNow
            };
        }
        _matches[matchId] = state;
        _ = RunSimulationAsync(state);
        return matchId;
    }

    public CommandAck HandleCommand(PlayerCommand cmd)
    {
        if (cmd == null || !_matches.TryGetValue(cmd.matchId, out MatchState match))
            return new CommandAck { authoritative = false };
        if (!match.Players.TryGetValue(cmd.playerId, out PlayerState p) || !p.Alive)
            return new CommandAck { authoritative = false };
        if (cmd.seq < p.LastSeq) return Ack(p);

        double dt = Math.Max(0.02, Math.Min(0.2, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - p.LastCommandMs) / 1000.0));
        float dx = cmd.x - p.X, dz = cmd.z - p.Z;
        float dist = (float)Math.Sqrt(dx * dx + dz * dz);
        float maxStep = (float)(10f * dt + 0.6f); // anti-teleport / speed hack clamp
        if (dist > maxStep && dist > 0.001f)
        {
            float k = maxStep / dist;
            p.X += dx * k;
            p.Z += dz * k;
        }
        else { p.X = cmd.x; p.Z = cmd.z; }
        p.Y = Math.Clamp(cmd.y, -4f, 250f);
        p.Yaw = cmd.yaw;
        p.LastSeq = cmd.seq;
        p.LastCommandMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // Validated firing bit (1 = fire) applies minimal authoritative damage cooldown to nearby targets
        if ((cmd.buttons & 1) != 0)
        {
            float ax = cmd.aimX - p.X, az = cmd.aimZ - p.Z;
            float alen = (float)Math.Sqrt(ax * ax + az * az);
            if (alen > 0.01f)
            {
                ax /= alen; az /= alen;
                foreach (PlayerState other in match.Players.Values)
                {
                    if (other.Id == p.Id || !other.Alive) continue;
                    float ox = other.X - p.X, oz = other.Z - p.Z;
                    float proj = ox * ax + oz * az;
                    float perp = Math.Abs(ox * -az + oz * ax);
                    if (proj > 2f && proj < 140f && perp < 1.6f)
                    {
                        float dmg = 22f * (1f - proj / 180f);
                        other.Health -= dmg;
                        p.DamageDealt += dmg;
                        if (other.Health <= 0f)
                        {
                            other.Health = 0f;
                            other.Alive = false;
                            p.Kills++;
                            lock (match.Events) match.Events.Add($"{p.Name} eliminated {other.Name}");
                        }
                        break;
                    }
                }
            }
        }
        return Ack(p);
    }

    private static CommandAck Ack(PlayerState p) => new()
    {
        authoritative = true, x = p.X, y = p.Y, z = p.Z, seq = p.LastSeq
    };

    public MatchSnapshot GetSnapshot(string matchId)
    {
        if (!_matches.TryGetValue(matchId, out MatchState m)) return null;
        List<RemotePlayer> players = new();
        int alive = 0;
        foreach (PlayerState p in m.Players.Values)
        {
            if (p.Alive) alive++;
            players.Add(new RemotePlayer
            {
                id = p.Id, name = p.Name, x = p.X, y = p.Y, z = p.Z, yaw = p.Yaw,
                health = p.Health, kills = p.Kills, alive = p.Alive, weaponId = p.WeaponId
            });
        }
        string[] events;
        lock (m.Events)
        {
            events = m.Events.TakeLast(8).ToArray();
            m.Events.Clear();
        }
        return new MatchSnapshot
        {
            matchId = matchId,
            tick = m.Tick,
            serverTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            aliveCount = alive,
            zoneX = m.ZoneX, zoneZ = m.ZoneZ, zoneRadius = m.ZoneRadius,
            players = players.ToArray(),
            events = events
        };
    }

    public (int placement, int kills, float damage, float survivalSeconds, bool booyah)? GetPlayerResult(string matchId, string playerId)
    {
        if (!_matches.TryGetValue(matchId, out MatchState m)) return null;
        if (!m.Players.TryGetValue(playerId, out PlayerState p)) return null;
        int alive = m.Players.Values.Count(x => x.Alive);
        int placement = p.Alive ? 1 : alive + 1;
        return (placement, p.Kills, p.DamageDealt, (float)(DateTime.UtcNow - m.StartedAt).TotalSeconds, p.Alive && alive == 1);
    }

    private async Task RunSimulationAsync(MatchState match)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (true)
        {
            await Task.Delay(50); // 20 Hz authoritative tick
            if (match.Finished) break;
            match.Tick++;
            float elapsed = (float)(DateTime.UtcNow - match.StartedAt).TotalSeconds;
            float wait = 60f;
            float shrink = 65f;
            int phase = 0;
            float t = elapsed;
            while (phase < 7 && t > wait + shrink)
            {
                t -= wait + shrink;
                phase++;
                wait = Math.Max(12f, 45f - phase * 4f);
                shrink = Math.Max(20f, 60f - phase * 5f);
            }
            match.Phase = phase;
            float targetRadius = 480f * (float)Math.Pow(0.70, phase + 1);
            match.ZoneRadius = Math.Max(8f, Math.Min(match.ZoneRadius, targetRadius + (elapsed % (wait + shrink)) * 0.25f));
            if (elapsed > wait) match.ZoneRadius = Math.Max(targetRadius, match.ZoneRadius - 0.65f);

            float zoneDamage = 1f + phase * 4f;
            foreach (PlayerState p in match.Players.Values)
            {
                if (!p.Alive) continue;
                float dist = (float)Math.Sqrt((p.X - match.ZoneX) * (p.X - match.ZoneX) + (p.Z - match.ZoneZ) * (p.Z - match.ZoneZ));
                if (dist > match.ZoneRadius)
                {
                    p.Health -= zoneDamage * 0.05f;
                    if (p.Health <= 0f) { p.Health = 0f; p.Alive = false; }
                }
                if (p.IsBot && DateTime.UtcNow >= p.BotNextMove)
                {
                    p.BotNextMove = DateTime.UtcNow.AddMilliseconds(300 + _rng.Next(400));
                    float angle = (float)(_rng.NextDouble() * Math.PI * 2);
                    float radius = (float)(_rng.NextDouble() * Math.Max(5, match.ZoneRadius * 0.8));
                    p.BotTarget = new Vector2(match.ZoneX + (float)(Math.Cos(angle) * radius),
                                              match.ZoneZ + (float)(Math.Sin(angle) * radius));
                }
                if (p.IsBot && dist > match.ZoneRadius * 0.9f)
                {
                    float bx = p.BotTarget.X - p.X, bz = p.BotTarget.Y - p.Z;
                    float blen = (float)Math.Sqrt(bx * bx + bz * bz);
                    if (blen > 0.1f) { p.X += bx / blen * 0.22f; p.Z += bz / blen * 0.22f; p.Yaw = (float)(Math.Atan2(bx, bz) * 180 / Math.PI); }
                }
            }
            if (match.Players.Values.Count(x => x.Alive) <= 1 && sw.Elapsed.TotalSeconds > 10)
                match.Finished = true;
        }
    }
}

public struct Vector2
{
    public float X, Y;
    public Vector2(float x, float y) { X = x; Y = y; }
}
