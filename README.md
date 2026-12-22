<div align="center">

![Voidstrike Royale](Assets/Resources/Art/logo.png)

# VOIDSTRIKE ROYALE

**A complete 3D Battle Royale for Android — built in Unity 6 (C#), 100% original code & art.**

50 fighters drop from a cargo plane onto a huge island, loot, fight and outrun the
shrinking safe zone. Last one standing hears the **Booyah!**

[![Build Android](https://github.com/Akshayapis/Fullgame/actions/workflows/build-android.yml/badge.svg)](https://github.com/Akshayapis/Fullgame/actions/workflows/build-android.yml)

</div>

> Fully **offline** gameplay (1 player + 49 intelligent AI bots) — no server, no account, no internet needed to play.
> Production online architecture (authoritative servers, matchmaking, server-validated rewards, Play Billing) is designed and wired behind interfaces — see [`Docs/ONLINE_SERVER.md`](Docs/ONLINE_SERVER.md).

---

## 🎮 What's in the game

| Feature | Implementation |
|---|---|
| **3 maps** | **Greenland** (city, port, military base, farm, canal+bridge), **Desert Storm** (sand, palms, haze), **Snowfall** (snow pines, snowfall particles) — one island engine, three full themes |
| **50-combatant matches** | 1 player + 49 bots with names, outfits, skills (Rookie/Skilled/Pro): they parachute to POIs, loot & upgrade gear, rotate to the zone, take cover, heal, burst-fire with aim error, and some drive vehicles |
| **Plane drop** | Cargo plane flyover with spinning props → tap **JUMP** → freefall steering → **OPEN PARACHUTE** → flare landing |
| **Guns** | 7 guns + knife: VK-416, Viper SMG, S9 Shotgun, LR-98 Sniper, Longbow DMR, MG-7 LMG, P9 — auto/semi/bolt, pellets, recoil, ADS zoom + scopes, reloads, tracers, muzzle flash, hitmarkers, grenades (throwable, AoE) |
| **Loot & gear** | Weapons, ammo, medkits/bandages, grenades, Armor/Helmet Lv2-3, Backpack Lv1-3, 2x/4x scopes, grips, extended mags, stocks — ~240 contested pickups per match |
| **Safe zone** | Shrinking phases with glowing wall + next-zone preview, escalating damage, warnings, minimap rings |
| **Vehicles** | Jeep, Buggy, Truck, Sedan — drive with touch GAS/BRAKE or WASD, run-overs, crash damage, explosions, AI drivers |
| **HUD** | Enemies Alive / Kills, zone timer, circular minimap (gunfire dots, vehicles, zone), compass, health+armor bars, big ammo counter, weapon slots, kill feed, damage direction indicator, scope overlay |
| **Lobby** | Animated 3D lobby (character podium, parked jeep, port backdrop), profile card with level/XP, coins+diamonds, map/mode selector, NEW WEAPONS banner, bottom bar: Name / Rate Us / Policy / Games / Setting / Quit |
| **Inventory & Store** | **Booyah Store** — diamond packs (Play Billing ready), coin exchange, weapon skins (24K Gold, Neon Viper…), outfits (Kitsune Fox mask!), emotes (wave/dance/hero/spray) |
| **Progression** | XP & levels, coins/diamonds from kills/damage/placement/wins, daily missions, achievements, match history, daily rewards — all persisted on-device |
| **Modes** | Offline Battle Royale (full 50) + Practice (10 bots, instant spawn, endless respawn) |
| **Sound** | 100% synthesized audio (no assets): gunshots, explosions, footsteps, reloads, plane/engine/parachute loops, Booyah sting, lobby/match music |
| **Controls** | Landscape touch: dynamic joystick, drag-look, FIRE/AIM/JUMP/RELOAD/FRAG/CROUCH/PRONE cluster, contextual button (JUMP / PARACHUTE / PICK UP / ENTER). Desktop WASD+mouse also works in the editor |
| **Performance** | Built-in render pipeline, merged static world geometry (<20 draw calls for the map), pooled effects, staggered AI ticks, 4 graphics tiers with auto-detection for low-end phones (30 fps tier for 2 GB devices) |

Everything is **procedurally generated in code** — textures, world geometry,
characters, gun models, vehicles and sounds are all created at runtime from
C#. The repository ships zero binary game assets, so it builds cleanly in CI.

## 📱 Build the Android game (APK + AAB)

### Option A — GitHub Actions (recommended)
1. In Unity Hub, create a **Personal (free) license** and export the `.ulf` file.
2. Repo **Settings → Secrets and variables → Actions** → add:
   `UNITY_LICENSE` (license contents), `UNITY_EMAIL`, `UNITY_PASSWORD`.
3. **Actions → Build Android (APK + AAB) → Run workflow.**
4. Download `VoidstrikeRoyale.apk` (sideload) or `VoidstrikeRoyale.aab` (Play Store) from the run artifacts.

The workflow (`.github/workflows/build-android.yml`) installs Unity
`6000.0.0f1`, generates all scenes (`Voidstrike.Editor.AndroidBuild` →
`SceneBuilder`), applies player settings (IL2CPP, ARM64, landscape,
`com.voidstrike.royale`, SDK 24–35) and builds both formats.

### Option B — Unity Editor
1. Install **Unity 6 (6000.0.0f1)** with Android Build Support.
2. Open the project, run menu **Voidstrike → Setup Project (Android)**, then
   **Voidstrike → Build All Scenes** (CI does this automatically).
3. **File → Build Settings → Android → Build** (APK) or tick *Build App Bundle* (AAB).

> Sideload the APK on any Android 7+ (API 24+) phone, landscape, ~250 MB.

## 🛠 Project structure

```
Assets/
  Scripts/
    Core/      DataModels, ConfigDatabase, ProfileService (XP/missions/achievements/history),
               EconomyService (currencies, server-validated rewards, billing), Combatant, BootScene, MatchScene
    Player/    PlayerController (move/drop/vehicles), ThirdPersonCamera, CharacterModel, ActorFactory
    AI/        EnemyAI (50-fighter bot brains)
    Weapons/   WeaponSystem (firing/recoil/grenades/FX), WeaponModels (procedural guns)
    World/     WorldGenerator (3 maps), MapThemes, ProceduralTextures, PropFactory (merged static meshes)
    Vehicles/  VehicleController (arcade driving, AI drivers, explosions)
    Match/     MatchManager (whole match + rewards), SafeZone, PlaneDrop, LootPickup, Minimap
    UI/        HUD, TouchControls, UIFactory, LobbyScene (store/inventory/profile/settings)
    Audio/     AudioManager (all-synthesized SFX + music)
    Online/    OnlineInterfaces (authoritative-server contracts, offline impl)
    Editor/    SceneBuilder, ProjectSetup, AndroidBuild (CI pipeline)
  Resources/
    Art/       launcher-icon.png (1024), splash.png, logo.png  (Tools/generate_art.py)
    Config/    weapons.json, skins.json, store.json  (tune the game without recompiling)
ProjectSettings/  Unity 6 settings (layers/tags/input/quality/scenes wiring)
.github/workflows/build-android.yml   APK + AAB CI builds
Docs/ONLINE_SERVER.md                 multiplayer + anti-cheat + billing design
```

All gameplay data (weapon stats, skin/outfit/emote prices, store packs) lives
in `Assets/Resources/Config/*.json` with in-code fallbacks.

## 🎯 Controls

| Action | Touch | Desktop (editor) |
|---|---|---|
| Move / Sprint | Left joystick (push far = sprint) | WASD / Arrows, Shift |
| Look | Drag right side | Hold Right-Mouse + drag, or Arrows |
| Fire / Aim | FIRE button (hold) / AIM toggle | Left-Click / Right-Mouse |
| Jump | JUMP | Space |
| Reload / Switch weapon | RELOAD / tap slots | R / 1, 2, 3, Q, wheel |
| Grenade / Heal | FRAG / HEAL | G / H |
| Crouch / Prone | CROUCH / PRONE | C / X |
| Interact (pickup, vehicle, parachute) | Context button | E / Space (chute) |
| Emote | EMOTE | T |
| Drive | GAS / BRAKE + joystick steer | WASD |

## 🗺 Maps

- **Greenland** — Neo Bay City (enterable low-rises + towers), Central School,
  Warehouse District, Container Port (stacked containers, gantry cranes, fuel
  tanks), Military Base (walls, tents, sandbags, watchtowers), Gas Station,
  Willow Farm, canal + bridge, ring roads and forests.
- **Desert Storm** — same island re-themed: sand, palms & cacti, orange haze,
  long sight-lines.
- **Snowfall** — snowfield island, pine forests, falling snow, frozen palette.

## 🌐 Online multiplayer (roadmap built-in)

Offline is the shipping mode. The production design — authoritative dedicated
servers (same Unity project, headless), HTTPS wallet/matchmaking services,
server-recomputed rewards, Play Integrity, Google Play Billing verification —
is documented in [`Docs/ONLINE_SERVER.md`](Docs/ONLINE_SERVER.md), with the
client contracts already in `Assets/Scripts/Online/` and reward claims queued
in `EconomyService`. Protocol examples: [`Docs/server-protocol.json`](Docs/server-protocol.json).

## 📄 License / notes

Original fan-made project created for learning and portfolio use. All code,
art and names in this repository are original. Weapon/map names are invented;
any resemblance to other games is limited to genre conventions (battle-royale
format, HUD layout).

Run `python3 Tools/generate_art.py` to regenerate the icon/splash/logo art.
