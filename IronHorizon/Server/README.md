# Iron Horizon Authoritative Server (.NET 8)

Optional online backend for matchmaking, authoritative 20 Hz simulation, WebSocket snapshots,
HMAC-signed reward validation and Booyah Store ledger. Offline Battle Royale and Practice modes
do **not** require this server.

## Run locally

```bash
cd IronHorizon/Server
export IH_SERVER_SIGNING_KEY="change-me-to-a-long-random-secret"
export IH_PUBLIC_ENDPOINT="http://127.0.0.1:8080"
dotnet run
```

Health check: `GET http://127.0.0.1:8080/health`

## Docker

```bash
docker build -t ironhorizon-server IronHorizon/Server
docker run -p 8080:8080 -e IH_SERVER_SIGNING_KEY="change-me" -e IH_PUBLIC_ENDPOINT="https://your-host" ironhorizon-server
```

## Connect the Unity client

Put your server origin (e.g. `https://api.yourdomain.com`) on the first line of
`IronHorizon/Assets/Resources/NetworkConfig.txt` and set the same secret in
`IronHorizon/Assets/Scripts/Core/GameConstants.cs` (`ServerSigningKey`) or build with
server-side signing in offline mode disabled. For production, load the signing key from a
protected config rather than embedding it in the client.

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/matchmaking/join` | Enqueue for a 50-slot match |
| GET | `/api/matchmaking/ticket/{id}` | Poll queue status / match assignment |
| POST | `/api/matchmaking/cancel` | Leave queue |
| POST | `/api/match/command` | 20 Hz validated player input |
| GET | `/api/match/state?matchId=` | JSON snapshot |
| WS | `/ws/match?matchId=&playerId=` | 20 Hz WebSocket snapshot stream |
| POST | `/api/rewards/validate` | HMAC verification + authoritative reward issuance |
| POST | `/api/store/purchase` | Server-validated store ledger |
| GET | `/api/profile/sync?playerId=` | Currency / cosmetic ledger |

## Security notes

- Rewards are signed with HMAC-SHA256 and replay-protected by nonce.
- Authoritative kills, damage and placement bounds are enforced when the match was simulated on this server.
- Offline match results are accepted only at reduced rates for local progression sync.
- For production deployment add TLS, rate limiting, persistent storage (PostgreSQL/Redis),
  account authentication, and Google Play Billing for real-money diamond purchases.
