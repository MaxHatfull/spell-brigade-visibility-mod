# Spell Brigade Visibility Mod

A BepInEx mod for **The Spell Brigade** that adds an additive **red highlight to enemies**, an additive **green highlight to allies** (wizards), a bright **magenta highlight to health potions**, a **cyan highlight to scrolls / artifact chests**, and a **line from your wizard to active pings**, without modifying any game files.

## Usage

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
| `General.RescanInterval` | `0.5` | Seconds between scans for spawned/despawned characters. |
| `Colors.Enemy` | `#FF2828` | Enemy highlight color (HTML color). |
| `Colors.Ally` | `#28FF50` | Ally highlight color (HTML color). |
| `Colors.HealthPotion` | `#FF00FF` | Health potion highlight color (HTML color). |
| `Colors.Scroll` | `#00FFFF` | Scroll / artifact chest highlight color (HTML color). |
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

Only `MeshRenderer` and `SkinnedMeshRenderer` are considered, so particles, trails, beams and other VFX are left alone.

**Discovery:** enemies come from the game's own `Enemy.AllEnemies` static list, using `Enemy.visualsRoot` when present; allies are found via `PlayerMotor` components (skipped for the local player if `HighlightLocalPlayer` is off); health potions via `HealthPickup` components, highlighting only their `Visual` subtree (the bottle + fluid) rather than the ground circle/respawn effects; scrolls via `ArtifactChestWithPickup` (chests) plus standalone `ArtifactPickUp` scroll models that aren't part of a chest. Chests that are also enemies (cursed/mimic chests) keep the red enemy highlight instead of cyan. New spawns are picked up by a rescan every `RescanInterval` seconds; dead characters, collected potions and scene changes are pruned automatically.

Note: the game's own hit-flash briefly overrides the highlight when something takes damage; the highlight returns on the next frame. That's the game's damage feedback, not the mod turning off.

**Ping lines:** a Harmony postfix on `PingPerformer.PerformPing` reports every ping (object pings and ground/location pings, on all clients) together with the game's own ping visibility duration. While a ping is active, a world-space `LineRenderer` (additive, camera-facing, width/color configurable) is drawn from the local wizard's chest to the ping's `pingableTransform` (or the ping object's position), updated every frame so it follows moving targets and your own movement. Re-pinging the same object extends the line instead of duplicating it; lines disappear when the ping expires, is deactivated, or its target is destroyed.

### Project layout

```
src/VisibilityMod/
  VisibilityMod.csproj     # net6.0, references BepInEx core + interop assemblies from the game dir
  PluginInfo.cs            # GUID / name / version
  HighlightKind.cs         # Enemy / Ally / HealthPotion / Scroll categories
  Plugin.cs                # entry point: config, IL2CPP injection, controller GameObject
  ModConfig.cs             # BepInEx config entries + color/key parsing
  HighlightController.cs   # injected MonoBehaviour: hotkeys, discovery, per-frame apply
  HighlightTarget.cs       # per-character renderer tracking, emission/overlay setup, cleanup
  HighlightMaterials.cs    # additive material + emission property helpers
  PingLineController.cs    # injected MonoBehaviour: ping line lifetime + LineRenderer management
  PerformPingPatch.cs      # Harmony postfix on PingPerformer.PerformPing
```

## Environment (local)

| Item | Value |
| --- | --- |
| Game install | `E:\SteamLibrary\steamapps\common\The Spell Brigade` |
| Steam AppID | `2904000` |
| Steam buildid | `27205166` |
| Executable | `TheSpellBrigade.exe` (`TheSpellBrigade_Data\app.info`: `BoltBlasterGames` / `TheSpellBrigade`) |
| Engine | Unity `6000.0.74f1` (Unity 6), Universal Render Pipeline (URP) |
| Scripting backend | IL2CPP (`GameAssembly.dll`, IL2CPP metadata v31.1) |
| Mod loader | BepInEx `6.0.0-be.788` (IL2CPP x64), installed into the game folder |

### BepInEx setup (already done)

Installed from the Thunderstore **BepInExPack IL2CPP 6.0.788** pack into the game folder: `winhttp.dll`, `.doorstop_version`, `doorstop_config.ini`, `dotnet/` (bundled .NET 6 runtime), `BepInEx/`, plus the pack's `changelog.txt`.

The game was launched once so BepInEx could generate interop assemblies into `BepInEx/interop/` (179 DLLs) and Unity base libs into `BepInEx/unity-libs/`. These live in the game folder and are not tracked in git. If the game updates, delete `BepInEx/interop` and let it regenerate, then rebuild the mod.

Notes:
- The game's own code lives in the generated **`BepInEx/interop/Runtime.dll`** (global namespace; `Assembly-CSharp.dll` only has a few helper types). Useful classes: `Enemy` (with `AllEnemies`, `visualsRoot`), `PlayerMotor`, `PlayerHealthContainer`, `HealthContainer`.
- `BepInEx/LogOutput.log` is written on each launch and includes Unity log lines plus the mod's diagnostics.
- Character/enemy shaders are ShaderGraph-based (`Shader Graphs/BakedVertexAnimation_Lit`, `SketchySkin`, `FrameAnimationLit`, `UniversalLit`, ...). URP `Unlit`, `Particles/Unlit` and `Lit` are also present in the build, which is what the overlay fallback uses.

### Toolchain

- `git` 2.50.1 on PATH.
- .NET SDK `10.0.405` installed user-wide at `C:\Users\maxha\.dotnet` (via `dotnet-install.ps1`, no admin needed) and on the user `PATH` as `%USERPROFILE%\.dotnet`. Restart open terminals after a fresh install so they pick up the new `PATH`.
- `ilspycmd` at `%TEMP%\opencode\tools\ilspycmd.cmd` for decompiling/inspecting interop assemblies.
- Python + UnityPy in `%TEMP%\opencode\venv` for offline inspection of game assets (shader names/properties).

## Build details

`GameDir` defaults to the install path above; override with `-p:GameDir=...` or the `SPELL_BRIGADE_DIR` environment variable. The build copies `VisibilityMod.dll` + `.pdb` to `<GameDir>\BepInEx\plugins\VisibilityMod\`.

Two IL2CPP quirks worth knowing: `BasePlugin` lives in `BepInEx.Unity.IL2CPP`, and `<Nullable>` must stay `disable`d because of the `Il2Cppmscorlib` reference.

## Status

- BepInEx installed; plugin loads, config file is generated, and the injected controller's update loop runs (verified via logs).
- Highlight discovery/emission/overlay logic implemented and **verified working in a solo run** (red enemies, green wizards).
- Highlights are re-applied in `RenderPipelineManager.beginCameraRendering` (after all game scripts have run for the frame) so game scripts that rewrite `MaterialPropertyBlock`s later in the frame can't make the highlight flicker; `LateUpdate` remains as a fallback. Material/renderer swaps on a character trigger a strategy rebuild.
- **Next:** polish as needed (colors/intensity defaults, outline/rim variants), optionally package for Thunderstore.
