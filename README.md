# IRON HORIZON: Battle Royale

A complete, original **3D Android Battle Royale game** built in **Unity 6 (6000.0.40f1) + C#**,
with offline gameplay for **50 combatants**, three large procedural maps, an authoritative
online server, and automated Android APK/AAB build pipelines.

- **Package / Application ID:** `com.pro.game.BattlegroundSurvival` (matches the referenced Play Store listing ID)
- **Studio:** Arina Studios
- **Engine:** Unity 6 LTS, Built-in Render Pipeline, IL2CPP, Gradle, minSdk 24 / targetSdk 35
- **Orientation:** Sensor landscape, multi-touch Android controls (with keyboard/mouse fallback in Editor)

> **Status / Honesty note:** This repository contains the **complete Unity 6 source project**,
> generated original artwork, textures, shaders, scenes, the authoritative .NET 8 server, and
> GitHub Actions build workflows. **Pre-built APK/AAB binaries are not included** because this
> development sandbox has no Unity Editor, Unity license, JDK, or Android SDK, and the GitHub
> token used to create this project cannot set repository secrets. Follow
> [Automated Android Builds](#automated-android-builds) or [Local Build](#local-build) below to
> produce signed installable binaries. Everything else is implemented end-to-end.
>
> **CI status:** `Validate Project` passes (64 C# scripts, 118 types, 5 scenes, 8 prefabs, and
> `dotnet build` of the .NET 8 authoritative server). `Build Android APK & AAB` parses cleanly and
> stops at the explicit `Unity license check` step until `UNITY_LICENSE`, `UNITY_EMAIL`, and
> `UNITY_PASSWORD` are added under **Settings → Secrets and variables → Actions**; then trigger
> **Actions → Build Android APK & AAB → Run workflow** to generate signed APK and AAB artifacts.

---

## Features

| Requirement | Implementation |
|---|---|
| 3D Unity 6 + C# game | 64 C# scripts, 5 Unity scenes, custom vertex-color shader, zero missing prefab/binary references |
| Original name, logo, launcher icon, splash | `IRON HORIZON`, generated `logo.png`, `splash.png`, 5-density `app_icon.png` mipmaps |
| 3D main lobby | Hangar with animated character on rotating pedestal, 3 rotating display vehicles, map/mode selection, emote trigger |
| Huge open world | 1024–1152 m procedural maps with cities, enterable multi-floor houses, roads, bridges, rivers, forests, military bases, radar stations, harbors, camps, 400+ loot anchors |
| 3 original maps | **Greenland** (valleys/river/pine forests), **Desert Storm** (dunes/desert cities/mesa base), **Snowfall** (alpine villages/frozen lake/radar fortress) |
| 50 combatants | 1 human + 49 intelligent AI bots in Offline Battle Royale |
| Airplane drop | Cargo plane flight, jump, free fall with steering, auto/manual parachute, safe landing & fall damage |
| Combat | 10 weapons, 7 attachments, hitscan ballistics, spread, recoil, ADS zoom, reload, ammo, frag/smoke grenades, weapon switching, armor/helmet mitigation, headshots, hit markers, tracers |
| Loot & equipment | Weapons, ammo, medkits, bandages, energy drinks, 3-tier vests/helmets/backpacks, optics, suppressors, grips, grenades; death drops |
| Intelligent AI | Perception/LOS, A* grid navigation, loot comparison & pickup, burst-fire aiming with lead/error, strafing, cover selection, healing, zone rotation, vehicle driving, bot-vs-bot combat |
| Safe zone, HUD, Booyah | 8 shrinking phases with escalating blue-zone damage, baked minimap with zone rings & gunshot pings, alive counter, kill feed, kill/death results, Booyah victory & celebration |
| Vehicles | Buggy, Jeep, Sedan, Motorcycle: enter/exit, throttle/steer/brake/boost, fuel, damage/explosion, engine audio, AI autopilot |
| Cosmetics & Store | Character skins, outfits, weapon skins, emotes, Booyah Store with Coins & Diamonds, bundles, daily gift |
| Rewards & Progression | XP/levels, missions, achievements, match history, HMAC-signed server-validated rewards with offline queue & reconciliation |
| Modes | Offline Battle Royale, Practice (24 bots, respawns, no zone damage), Online Battle Royale |
| Online architecture | Matchmaking queue, 50-slot authoritative .NET 8 server at 20 Hz, command validation, 10 Hz HTTP snapshots + 20 Hz WebSocket stream, client reconciliation, remote avatar rendering, server-validated store ledger |
| Audio & graphics | Procedurally synthesized gunshots (per weapon + suppressed), footsteps, explosions, engine loop, wind/parachute, UI, fanfare & background music; procedural humanoid animations, instanced forests/rocks, pooled effects |
| Android optimization | Low/Medium/High quality tiers, adaptive FPS downshifting, combined static meshes, GPU instancing capped at 512 matrices/draw, object pooling, 256 px compressed textures, IL2CPP stripping, ETC2/ASTC, 30/60 fps cap |

---

## Project Structure

```
IronHorizon/                      Unity 6 project root
  Assets/
    Scenes/                       Boot, Lobby, BattleGreenland, BattleDesertStorm, BattleSnowfall
    Scripts/
      Core/                       GameBootstrap, GameConstants, SceneLoader, SaveSystem, Utilities, ...
      Player/                     PlayerController, CharacterRig, TouchInput, PlayerCamera, PlayerInventory, EmoteController
      Combat/                     Firearm, WeaponData, AttachmentData, WeaponInstance, DamageSystem, Grenade, CombatEffects
      AI/                         BotController, BotBrain, NavigationGrid
      World/                      MatchManager, WorldBuilder, TerrainBuilder, StructureFactory, SafeZone,
                                  Vehicle, AirplaneDrop, LootItem, LootSpawner, InstancedPropRenderer, MapDatabase
      Lobby/                      LobbyManager, LobbyShowroom
      UI/                         MainMenuUI, BattleHUD, MinimapUI, InventoryUI, StoreUI, ProfileUI, SettingsUI, UIRoot, SplashScreenUI
      Progression/                PlayerProfile, ProfileManager, Catalog, RewardService
      Network/                    MatchmakingClient, AuthoritativeClient, ServerRewardClient, OnlineBridge, NetworkConfig
      Audio/                      AudioManager, ProceduralAudio
      Editor/                     BuildPipeline, SceneSetup
    Shaders/IH_VertexColor.shader
    Resources/                    UI/logo.png, UI/splash.png, Textures/*.png, Prefabs/*.prefab, NetworkConfig.txt
    Plugins/Android/              AndroidManifest.xml, mainTemplate.gradle, proguard-user.txt, res/mipmap-*/app_icon.png
  ProjectSettings/                Unity 6 player, quality, graphics, input, build settings
  Packages/manifest.json
  Server/                         .NET 8 authoritative server + Dockerfile + README
Tools/
  generate_brand_assets.py        Deterministic original logo, icons, splash and tileable textures
  generate_scenes.py              Generates the 5 Unity scene YAML files
  generate_meta.py                Generates deterministic .meta GUIDs
  validate_project.py             Static project integrity checks (runs in CI)
.github/workflows/
  validate.yml                    Static checks + server dotnet build
  android-build.yml               Automated Unity 6 APK & AAB builds
```

---

## Installation Instructions

### Play / Test in Unity Editor (recommended first step)

1. Install **Unity Hub** and **Unity 6 LTS (6000.0.40f1 or newer 6000.x)** with the
   **Android Build Support** module (Android SDK & NDK, OpenJDK).
2. Clone this repo and open the `IronHorizon` folder as a Unity project.
3. Allow Unity to import packages (only `com.unity.ugui` + built-in modules; no internet asset fetch needed).
4. Open `Assets/Scenes/Boot.unity` and press **Play**:
   - Splash → 3D Lobby → choose **BATTLE ROYALE** + map → **START BATTLE**.
   - Desktop controls: **WASD** move, **mouse drag (right button)** look, **left click** fire,
     **right click** aim, **R** reload, **E** pickup/heal, **G** grenade, **V/DRIVE** vehicle,
     **1/2/3** weapons, **Shift** sprint, **C** crouch, **Z** prone, **Space** jump, **Tab** backpack, **Esc** pause.
   - Android controls: left virtual joystick, right-side look drag, on-screen FIRE/AIM/JUMP/CROUCH/
     RELOAD/USE/NADE/DRIVE/SPRINT/BAG + weapon slot buttons.
5. Optional: run `IronHorizon > Setup > Generate All Scenes` from the Unity menu to regenerate scenes,
   and `IronHorizon > Setup > Configure Android Player Settings` to apply Android settings.

### Local Build

In Unity: **File > Build Settings > Android > Switch Platform**, then either
**IronHorizon > Build > Android APK** or **IronHorizon > Build > Android AAB**.

Command line (with Unity on PATH):

```bash
export IH_VERSION_NAME=1.0.0
export IH_VERSION_CODE=1
export IH_OUTPUT_DIR="$PWD/Builds"
export IH_KEYSTORE_PATH="/path/to/release.keystore"
export IH_KEYSTORE_PASS="..."
export IH_KEYALIAS_NAME="..."
export IH_KEYALIAS_PASS="..."
Unity -batchmode -nographics -quit -projectPath IronHorizon \
  -buildTarget Android -executeMethod IronHorizon.EditorTools.BuildPipeline.BuildAPK
# replace BuildAPK with BuildAAB for an Android App Bundle
```

### Automated Android Builds

`.github/workflows/android-build.yml` uses `game-ci/unity-builder@v4` with Unity 6 to produce
both **APK** and **AAB** artifacts on `workflow_dispatch` or `v*` tags. Add these repository secrets:

| Secret | Required | Purpose |
|---|---|---|
| `UNITY_LICENSE` | Yes | Unity 6 license file contents (`.ulf`) |
| `UNITY_EMAIL` | Yes | Unity account email |
| `UNITY_PASSWORD` | Yes | Unity account password |
| `ANDROID_KEYSTORE_BASE64` | For release signing | `base64 -w0 release.keystore` |
| `ANDROID_KEYSTORE_PASS` | For release signing | Keystore password |
| `ANDROID_KEYALIAS_NAME` | For release signing | Key alias |
| `ANDROID_KEYALIAS_PASS` | For release signing | Key password |
| `IH_SERVER_URL` | Optional | Online server origin written into `NetworkConfig.txt` at build time |
| `IH_SERVER_SIGNING_KEY` | Optional | Client HMAC signing key for online reward submissions |

Without a Unity license, GitHub-hosted runners cannot run Unity Editor, so the build jobs
fail fast with an explicit error. `validate.yml` runs on every push and verifies all C# structure
and compiles the .NET server without needing Unity.

---

## Online Server Setup

Offline Battle Royale and Practice Mode require **no server**. To enable online matchmaking and
server-validated rewards:

```bash
cd IronHorizon/Server
export IH_SERVER_SIGNING_KEY="a-long-random-secret-shared-with-client"
export IH_PUBLIC_ENDPOINT="https://your-server.example"
dotnet run
```

Then put `https://your-server.example` on the first line of
`IronHorizon/Assets/Resources/NetworkConfig.txt` and use the same signing key in
`GameConstants.ServerSigningKey`. See `IronHorizon/Server/README.md` for endpoints, Docker
deployment and production hardening notes.

---

## Asset & Licensing Notes

- All artwork (logo, splash, launcher icon, 17 tileable surface textures), 3D models (procedural
  meshes), animations (procedural rigs), and audio (synthesized waveforms) are **original** and
  generated by this repository's tooling — no third-party/copyrighted assets are bundled.
- Unity Engine and its built-in shaders remain subject to the Unity License Agreement; a valid
  Unity 6 license/seat is required to open, build and distribute the game.
- Google Play Billing is **not** integrated; Diamonds are an in-game earned currency and store
  purchases are validated locally/against the optional authoritative server ledger.

---

## Production Checklist (what is still needed to publish)

1. A **Unity 6 license** (Personal/Pro/Enterprise) and **Android signing keystore** secrets in GitHub.
2. Run `android-build.yml` to generate and test the signed **APK** and **AAB** on real devices.
3. Host the `.NET 8` authoritative server (TLS + persistent DB + account auth + rate limiting)
   and configure `IH_SERVER_URL` / `IH_SERVER_SIGNING_KEY` for online mode.
4. Integrate **Google Play Billing** if real-money diamond packs are desired.
5. Create the Play Store listing under `com.pro.game.BattlegroundSurvival`, upload the AAB,
   complete content rating / data safety declarations, and roll out.

*No existing repositories were modified or overwritten by this project.*
