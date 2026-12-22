using System.Collections.Concurrent;
using IronHorizon.Server.Models;

namespace IronHorizon.Server;

public class QueuedPlayer
{
    public string PlayerId;
    public string DisplayName;
    public int MapId;
    public string Region;
    public string TicketId;
    public DateTime EnqueuedAt;
}

/// <summary>Region-aware matchmaking that fills 50-slot matches with human players and AI backups.</summary>
public class MatchmakingService
{
    public const int SlotsPerMatch = 50;
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(12);

    private readonly Queue<QueuedPlayer> _queue = new();
    private readonly ConcurrentDictionary<string, MatchTicket> _tickets = new();
    private readonly AuthoritativeMatchServer _matches;
    private readonly string _publicEndpoint;
    private readonly object _lock = new();

    public MatchmakingService(AuthoritativeMatchServer matches, string publicEndpoint)
    {
        _matches = matches;
        _publicEndpoint = publicEndpoint;
        _ = RunTickLoopAsync();
    }

    public MatchTicket Join(JoinMatchRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.playerId)) throw new ArgumentException("playerId required");
        string ticketId = Guid.NewGuid().ToString("N");
        QueuedPlayer qp = new QueuedPlayer
        {
            PlayerId = req.playerId,
            DisplayName = string.IsNullOrWhiteSpace(req.displayName) ? "Survivor" : req.displayName,
            MapId = req.mapId,
            Region = string.IsNullOrWhiteSpace(req.region) ? "Global" : req.region,
            TicketId = ticketId,
            EnqueuedAt = DateTime.UtcNow
        };
        lock (_lock) _queue.Enqueue(qp);
        MatchTicket ticket = new MatchTicket
        {
            ticketId = ticketId,
            matchId = "",
            ready = false,
            playersInQueue = 1,
            requiredPlayers = SlotsPerMatch,
            assignedRegion = qp.Region,
            serverEndpoint = _publicEndpoint
        };
        _tickets[ticketId] = ticket;
        return ticket;
    }

    public MatchTicket GetTicket(string ticketId)
    {
        _tickets.TryGetValue(ticketId, out MatchTicket t);
        return t;
    }

    public bool Cancel(string ticketId)
    {
        return _tickets.TryRemove(ticketId, out _);
    }

    private async Task RunTickLoopAsync()
    {
        while (true)
        {
            try { Tick(); }
            catch (Exception ex) { Console.WriteLine("[Matchmaking] Tick error: " + ex.Message); }
            await Task.Delay(1000);
        }
    }

    private void Tick()
    {
        lock (_lock)
        {
            if (_queue.Count == 0) return;
            List<QueuedPlayer> batch = new();
            QueuedPlayer first = _queue.Peek();
            while (_queue.Count > 0)
            {
                QueuedPlayer next = _queue.Peek();
                if (next.MapId != first.MapId || next.Region != first.Region) break;
                batch.Add(_queue.Dequeue());
                if (batch.Count >= SlotsPerMatch) break;
            }
            bool enough = batch.Count >= SlotsPerMatch;
            bool waitedLongEnough = (DateTime.UtcNow - first.EnqueuedAt) >= MaxWait;
            if (!enough && !waitedLongEnough)
            {
                // Requeue and report progress
                foreach (QueuedPlayer p in batch) _queue.Enqueue(p);
                int count = _queue.Count(q => q.MapId == first.MapId && q.Region == first.Region);
                foreach (QueuedPlayer p in batch)
                    if (_tickets.TryGetValue(p.TicketId, out MatchTicket t)) t.playersInQueue = count;
                return;
            }

            string matchId = _matches.CreateMatch(first.MapId, batch.Select(p => (p.PlayerId, p.DisplayName)).ToArray(), SlotsPerMatch);
            foreach (QueuedPlayer p in batch)
            {
                if (_tickets.TryGetValue(p.TicketId, out MatchTicket t))
                {
                    t.matchId = matchId;
                    t.ready = true;
                    t.playersInQueue = batch.Count;
                }
            }
            Console.WriteLine($"[Matchmaking] Created match {matchId} ({batch.Count} humans, {SlotsPerMatch - batch.Count} AI)");
        }
    }
}
