# Spell Brigade Visibility Mod

A BepInEx mod for **The Spell Brigade** that adds an additive **red highlight to enemies**, an additive **green highlight to allies** (wizards), a **rainbow-cycling highlight to pickups** (health potions, scrolls / artifact chests and magnets), and a **line from your wizard to active pings**, without modifying any game files. Pickup colors can also be fixed (magenta potions, cyan scrolls, orange magnets) if you turn the rainbow effect off.

![The mod in action: enemies glow red, your wizard glows green](docs/screenshot.png)

## Install (for players)

You need **The Spell Brigade on Steam (Windows)** and about five minutes. No programming tools required.

There are two parts: **BepInEx** (the mod loader — you only ever install this once, and other mods use it too) and **VisibilityMod.dll** (this mod).

### Option A — with a mod manager (r2modman)

1. Install [r2modman](https://thunderstore.io/c/the-spell-brigade/p/ebkr/r2modman/) if you don't have it.
2. Open it, pick **The Spell Brigade**, and select your profile.
3. Install **BepInExPack IL2CPP** (by BepInEx) from the mod list.
4. Go to **Settings → Browse profile folder**.
5. Copy `VisibilityMod.dll` into `BepInEx\plugins\VisibilityMod\` there (create the `VisibilityMod` folder yourself).
6. Launch with **Start modded**.

### Option B — manual install (no mod manager)

1. In Steam, right-click **The Spell Brigade → Manage → Browse local files**. Leave that folder open.
2. Download [BepInExPack IL2CPP](https://thunderstore.io/c/the-spell-brigade/p/BepInEx/BepInExPack_IL2CPP/) (the **Download** button) and open the zip.
3. Inside the zip, open the `BepInExPack` folder and copy **everything in it** (the `BepInEx` and `dotnet` folders, `winhttp.dll`, `doorstop_config.ini`, ...) into the game folder, next to `TheSpellBrigade.exe`.
4. Start the game once, then close it. The first launch can take a minute while BepInEx sets itself up.
5. Copy `VisibilityMod.dll` into `BepInEx\plugins\VisibilityMod\` in the game folder (create the `VisibilityMod` folder yourself).
6. Launch the game as usual — the Steam **Play** button is fine.

### How to tell it's working

- A small console window titled **BepInEx ... TheSpellBrigade** opens alongside the game. That's the mod loader: minimize it, don't close it.
- In a run: enemies glow **red**, wizards **green**, pickups (health potions, scrolls/chests, magnets) **cycle through the rainbow**, and pinging draws a **line** from your wizard to the ping.
- **F9** toggles everything on/off.

### Changing colors or brightness

Open `BepInEx\config\maxhatfull.spellbrigade.visibilitymod.cfg` in Notepad (it's created the first time you run the game with the mod). Colors are HTML hex codes like `#FF00FF`; `Intensity` values are brightness (higher = brighter). Save the file and restart the game.

### Turning it off / uninstalling

- Just this mod: delete `VisibilityMod.dll` from `BepInEx\plugins\VisibilityMod\`.
- All mods at once: rename `winhttp.dll` in the game folder to `winhttp.dll.disabled` (rename it back to re-enable).

### Good to know

- Windows only, built for the current Steam version of the game. If the game updates and something stops working, ask whoever shared the mod with you for a new build.
- It's purely visual and only affects your own screen — your friends don't need it installed for you to use it. As with any mod, use it in multiplayer at your own risk.

## Build it yourself (development)

Prerequisites: a .NET SDK, and BepInEx installed in your game folder with the game launched once. Set `SPELL_BRIGADE_DIR` to your game folder (see **Build details** below).

1. Build (this also installs the plugin into the game folder):
   ```powershell
   dotnet build src\VisibilityMod\VisibilityMod.csproj -c Debug
   ```
2. Launch The Spell Brigade (through Steam or `TheSpellBrigade.exe`) and start a run.
3. In game:
   - **F9** — toggle highlights on/off.
   - **F8** — dump diagnostics to `BepInEx\LogOutput.log` (tracked character count, per-character renderer/shader strategy).

### Configuration

`BepInEx\config\maxhatfull.spellbrigade.visibilitymod.cfg` (created on first launch):

| Setting | Default | Meaning |
| --- | --- | --- |
| `General.Enabled` | `true` | Master switch (F9 flips it at runtime). |
| `General.HighlightEnemies` | `true` | Red enemy highlights. |
| `General.HighlightAllies` | `true` | Green ally highlights. |
| `General.HighlightLocalPlayer` | `true` | Also highlight your own wizard. |
| `General.HighlightHealthPotions` | `true` | Magenta health potion highlights. |
| `General.Intensity` | `1.25` | Character brightness multiplier (>1 pushes into HDR/bloom). |
| `General.HealthPotionIntensity` | `2` | Health potion brightness multiplier. |
| `General.HighlightScrolls` | `true` | Cyan scroll / artifact chest highlights. |
| `General.ScrollIntensity` | `1.75` | Scroll brightness multiplier. |
| `General.HighlightMagnets` | `true` | Magnet pickup highlights. |
| `General.MagnetIntensity` | `1.75` | Magnet brightness multiplier. |
| `Rainbow.HealthPotions` | `true` | Rainbow hue-cycling for health potions. |
| `Rainbow.Scrolls` | `true` | Rainbow hue-cycling for scrolls/chests. |
| `Rainbow.Magnets` | `true` | Rainbow hue-cycling for magnets. |
| `Rainbow.CycleDuration` | `1` | Seconds per full rainbow cycle (saturation/brightness come from the pickup's configured color). |
| `General.RescanInterval` | `0.5` | Seconds between scans for spawned/despawned characters. |
| `Colors.Enemy` | `#FF2828` | Enemy highlight color (HTML color). |
| `Colors.Ally` | `#28FF50` | Ally highlight color (HTML color). |
| `Colors.HealthPotion` | `#FF00FF` | Health potion highlight color (HTML color). |
| `Colors.Scroll` | `#00FFFF` | Scroll / artifact chest highlight color (HTML color). |
| `Colors.Magnet` | `#FF9500` | Magnet highlight color (HTML color). |
| `Input.ToggleKey` / `Input.DumpKey` | `F9` / `F8` | InputSystem key names. |
| `PingLines.Enabled` | `true` | Draw a line from your wizard to active pings. |
| `PingLines.Color` | `#FFD700` | Ping line color (HTML color). |
| `PingLines.Intensity` | `1.5` | Ping line brightness multiplier. |
| `PingLines.Width` | `0.06` | Line width in metres. |
| `PingLines.SeeThroughWalls` | `true` | Draw lines over world geometry if the shader allows it. |

## How it works

The mod never replaces or patches game assets; it works per-renderer at runtime with two strategies, chosen automatically from the shader of each character renderer:

1. **Emission (preferred):** many of the game's character shaders (e.g. `Shader Graphs/BakedVertexAnimation_Lit`) expose an HDR emission color (`_EmissionColor`, `_Emmision`, ...). The mod sets that color through a `MaterialPropertyBlock`, merged with the block the game itself writes (so hit-flash and animation properties are preserved). Emission is added on top of the normal shading — a genuinely additive highlight with no extra draw calls. If the shader has an emission map, it is overridden with white in the block so the highlight is not masked out.
2. **Additive overlay (fallback):** for shaders without emission, a duplicate `MeshRenderer`/`SkinnedMeshRenderer` is created as a child of the original, sharing the same mesh and (for skinned meshes) the same animated bones. Its material is either a clone of the original with `SrcBlend/DstBlend = One/One` (keeps shader-driven animation) or a URP unlit/particles material already present in the build, tinted red/green.

Only `MeshRenderer` and `SkinnedMeshRenderer` are considered, so particles, trails, beams and other VFX are left alone. For enemies and allies the mod prefers the game's own `HitEffectVisualizer.flashableRenderers` list (exactly the body renderers the game flashes on hit), which keeps ability/attack meshes out of the highlight. As extra safety, `Effects`/`VFX` subtrees are excluded and **additive overlays are never created for transparent materials** — duplicating large translucent VFX (e.g. the toad boss's pull cone) additively would wash out the screen.

**Discovery:** enemies come from the game's own `Enemy.AllEnemies` static list, using `Enemy.visualsRoot` when present; allies are found via `PlayerMotor` components (skipped for the local player if `HighlightLocalPlayer` is off); health potions via `HealthPickup` components, highlighting only their `Visual` subtree (the bottle + fluid) rather than the ground circle/respawn effects; scrolls via `ArtifactChestWithPickup` (chests) plus standalone `ArtifactPickUp` scroll models that aren't part of a chest; magnets via `MagnetPickup`, highlighting the `Magnet_ROOT` model (core + rim). Chests that are also enemies (cursed/mimic chests) keep the red enemy highlight instead of cyan. New spawns are picked up by a rescan every `RescanInterval` seconds; dead characters, collected potions and scene changes are pruned automatically.

Note: the game's own hit-flash briefly overrides the highlight when something takes damage; the highlight returns on the next frame. That's the game's damage feedback, not the mod turning off.

**Rainbow pickups:** health potions, scrolls and magnets cycle their highlight hue once per `Rainbow.CycleDuration` seconds (default 1s, Mario-star style). All rainbow pickups share one hue per frame, so they shift together. The configured pickup color still supplies saturation and brightness, and each kind can be switched back to a fixed color independently in the `Rainbow` section.

**Ping lines:** a Harmony postfix on `PingPerformer.PerformPing` reports every ping (object pings and ground/location pings, on all clients) together with the game's own ping visibility duration. While a ping is active, a world-space `LineRenderer` (additive, camera-facing, width/color configurable) is drawn from the local wizard's chest to the ping's `pingableTransform` (or the ping object's position), updated every frame so it follows moving targets and your own movement. Re-pinging the same object extends the line instead of duplicating it; lines disappear when the ping expires, is deactivated, or its target is destroyed.

### Project layout

```
src/VisibilityMod/
  VisibilityMod.csproj              # net6.0, references BepInEx core + interop assemblies from the game dir
  PluginInfo.cs                     # GUID / name / version
  Plugin.cs                         # entry point: config, IL2CPP injection, controller GameObjects
  ModConfig.cs                      # BepInEx config entries + color/key parsing (shared)
  Highlights/                       # namespace VisibilityMod.Highlights
    HighlightKind.cs                # Enemy / Ally / HealthPotion / Scroll / Magnet categories
    HighlightController.cs          # injected MonoBehaviour: hotkeys, rescan loop, per-frame apply
    HighlightSource.cs              # base class: target tracking, rescan/apply plumbing, rainbow rotation
    HighlightTarget.cs              # per-object renderer tracking, emission/overlay setup, cleanup
    HighlightMaterials.cs           # additive material + emission property helpers
    Sources/                        # one discovery source per category
      CharacterHighlightSources.cs  # enemies (Enemy.AllEnemies), allies (PlayerMotor)
      PickupHighlightSources.cs     # health potions, scrolls/chests, magnets
  PingLines/                        # namespace VisibilityMod.PingLines
    PingLineController.cs           # injected MonoBehaviour: ping line lifetime + LineRenderer management
    PerformPingPatch.cs             # Harmony postfix on PingPerformer.PerformPing
```

## Environment / compatibility

| Item | Value |
| --- | --- |
| Game install | Your Steam copy of **The Spell Brigade** (Steam → right-click the game → **Manage → Browse local files**); referred to below as `<GameDir>` |
| Steam AppID | `2904000` |
| Steam buildid (developed against) | `27205166` |
| Executable | `TheSpellBrigade.exe` (`TheSpellBrigade_Data\app.info`: `BoltBlasterGames` / `TheSpellBrigade`) |
| Engine | Unity `6000.0.74f1` (Unity 6), Universal Render Pipeline (URP) |
| Scripting backend | IL2CPP (`GameAssembly.dll`, IL2CPP metadata v31.1) |
| Mod loader | BepInEx `6.0.0-be.788` (IL2CPP x64), installed into the game folder |

### BepInEx setup

Install the Thunderstore **BepInExPack IL2CPP 6.0.788** pack into `<GameDir>` (see the player instructions above), then launch the game once. BepInEx generates interop assemblies into `BepInEx/interop/` and Unity base libs into `BepInEx/unity-libs/`; the build references those, so this first launch is required. These files live in the game folder and are not tracked in git. If the game updates, delete `BepInEx/interop` and let it regenerate, then rebuild the mod.

Notes:
- The game's own code lives in the generated **`BepInEx/interop/Runtime.dll`** (global namespace; `Assembly-CSharp.dll` only has a few helper types). Useful classes: `Enemy` (with `AllEnemies`, `visualsRoot`), `PlayerMotor`, `PlayerHealthContainer`, `HealthContainer`.
- `BepInEx/LogOutput.log` is written on each launch and includes Unity log lines plus the mod's diagnostics.
- Character/enemy shaders are ShaderGraph-based (`Shader Graphs/BakedVertexAnimation_Lit`, `SketchySkin`, `FrameAnimationLit`, `UniversalLit`, ...). URP `Unlit`, `Particles/Unlit` and `Lit` are also present in the build, which is what the overlay fallback uses.

### Toolchain

- `git` and a .NET SDK (any recent version; the project targets `net6.0`). If you don't have one: `winget install Microsoft.DotNet.SDK.10`, or use Microsoft's `dotnet-install.ps1` for a no-admin user-profile install.
- Optional, for inspecting the game's interop assemblies: `dotnet tool install -g ilspycmd`.
- Optional, for offline inspection of game assets (shader names/properties): Python with `pip install UnityPy`.

## Build details

The game folder is supplied by you — the repo has **no machine-specific paths** in it:

```powershell
# one time, for your own machine (new terminals afterwards pick it up):
[Environment]::SetEnvironmentVariable("SPELL_BRIGADE_DIR", "C:\path\to\The Spell Brigade", "User")
```

or pass it per build: `dotnet build src\VisibilityMod\VisibilityMod.csproj -p:GameDir="C:\path\to\The Spell Brigade"`.

The build copies `VisibilityMod.dll` + `.pdb` to `<GameDir>\BepInEx\plugins\VisibilityMod\`. **Close the game before building** — a running game locks the plugin DLL and the deploy step will fail.

Two IL2CPP quirks worth knowing: `BasePlugin` lives in `BepInEx.Unity.IL2CPP`, and `<Nullable>` must stay `disable`d because of the `Il2Cppmscorlib` reference.

## Status

- BepInEx installed; plugin loads, config file is generated, and the injected controller's update loop runs (verified via logs).
- Highlight discovery/emission/overlay logic implemented and **verified working in a solo run** (red enemies, green wizards).
- Highlights are re-applied in `RenderPipelineManager.beginCameraRendering` (after all game scripts have run for the frame) so game scripts that rewrite `MaterialPropertyBlock`s later in the frame can't make the highlight flicker; `LateUpdate` remains as a fallback. Material/renderer swaps on a character trigger a strategy rebuild.
- **Next:** polish as needed (colors/intensity defaults, outline/rim variants), optionally package for Thunderstore.

## Disclaimer

This mod was written with **AI assistance** (an AI coding agent), with human direction and in-game testing. It is provided **as-is, without warranty of any kind** — expect rough edges and use it at your own risk, especially in multiplayer. Game updates may break it. It is not affiliated with or endorsed by BoltBlasterGames; The Spell Brigade and all related assets belong to their respective owners.
