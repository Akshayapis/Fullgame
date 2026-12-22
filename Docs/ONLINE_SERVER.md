# Online Multiplayer & Authoritative Server Design

Voidstrike Royale ships **fully offline** (50 fighters: 1 player + 49 AI bots,
all simulated on-device). This document describes the production online
architecture the client is already wired for, so online play can be enabled
without changing gameplay code.

## What exists in the client today

| Piece | Location | Status |
|---|---|---|
| Transport abstraction | `Assets/Scripts/Online/` (interfaces) + `Economy.OnlineConfigured` | Offline transport runs the whole match; online transport plugs in behind the same interfaces |
| Reward validation | `Economy` + `OnlineRewardValidator` (`Assets/Scripts/Core/EconomyService.cs`) | Every coin/diamond grant is sanity-checked locally and **queued** in `Profile.pendingRewardClaims`. If a server URL is configured (`PlayerPrefs vs_server_url`), claims are POSTed to `/api/rewards/claim` with a bearer token |
| Match result signing | `MatchManager.FinishMatch` | Produces the canonical result (placement, kills, damage, map, coins, xp) that the server recomputes |
| Billing | `StoreBilling` (`EconomyService.cs`) | `TestMode` grants instantly for dev; production path documented below |

## Target production architecture

```
Android client ──HTTPS──▶ API Gateway ──▶ Wallet / Reward Service (Postgres + Redis)
     │                        │
     │                        └──▶ Matchmaking Service (queue, MMR, regions)
     └──UDP/TCP (tick sync)──▶ Dedicated Game Server (Unity headless build, authoritative)
```

### Dedicated server (authoritative)
- Unity **headless dedicated-server build** of this same project
  (`-batchmode -nographics`, renderers disabled). One process hosts one match.
- Transport behind the existing interfaces — recommended: **Mirror** (KCP/UDP)
  or Unity Netcode for Entities. The gameplay sim (weapons, zone, vehicles)
  is already split into combatant-centric code, so bots on the server simply
  become remote players; client-side prediction is only needed for the local
  shooter (server confirms damage via `Ballistics`-equivalent hitscan).
- Server authority rules:
  - Movement: server validates speed/position deltas (anti-speedhack).
  - Shooting: server re-casts rays from the client's claimed muzzle/aim with
    its own world state; damage numbers come from `weapons.json` server-side.
  - Loot/inventory: server owns spawns; client pickups are requests.
  - Zone: server drives `SafeZone` phases; clients render the same phases.
  - Match end: server computes placement/rewards; clients cannot forge them.

### Matchmaking
- Skill-based queue (ELO/MMR buckets), region ping selection, party support,
  reconnect grace period (cash-in-hand: session token + state snapshot).
- Fallback: fill lobbies with server-driven bots at low population hours
  (the same `EnemyAI` runs headless for them).

### Reward validation protocol (`/api/rewards/claim`)
Request:
```json
{ "claim": "coins:840:match:Greenland:1:<uuid>:<iso8601>" }
```
Server response (wallet is source of truth):
```json
{ "ok": true, "coins": 15230, "diamonds": 47, "level": 9, "xp": 120 }
```
Rules: recompute from the server's match event log; reject duplicates by
claim UUID; rate-limit per account; never credit more than the event log
supports. The client replaces its local wallet with the server snapshot.

### Google Play Billing (diamonds)
1. `BillingClient.launchBillingFlow(sku=pack.id)` (packs in `store.json`).
2. On purchase: POST receipt to `/api/billing/verify`.
3. Server validates with the Google Play Developer API, grants diamonds,
   marks the purchase token consumed. Client only credits after server OK.

### Anti-cheat layers
1. Client sanity bounds (already in `Economy`): per-grant caps.
2. Server recomputation of every reward (above).
3. Server-side raycasts / movement validation (above).
4. Signed match-event log (HMAC with a server secret) attached to results.
5. Play Integrity API verdict checked at login; flag-and-review, don't auto-ban.

## Enabling online in a build

1. Deploy the API + a game server (any container host; tick server needs
   low-latency UDP, 20-30 Hz sim is enough for this genre at 50 players).
2. In the client build set `vs_server_url` (or wire a build define) and an
   auth token after login (Google Sign-In recommended for Android).
3. Swap `OfflineTransport` for the network transport implementation behind
   the existing interfaces; bots become remote players.

Until then, offline play is complete and self-contained — no server required.
