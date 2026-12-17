# Spell Brigade Visibility Mod

A BepInEx mod for **The Spell Brigade** that adds an additive **red highlight to enemies**, an additive **green highlight to allies** (wizards), a **rainbow-cycling highlight to pickups** (health potions, scrolls / artifact chests and magnets), **world-space lines from your wizard to active pings and objective markers**, and **Windows text-to-speech for focused level-up cards and newly started objectives**, without modifying any game files. Pickup colors can also be fixed (magenta potions, cyan scrolls, orange magnets) if you turn the rainbow effect off.

![The mod in action: enemies glow red, your wizard glows green](docs/screenshot.png)

## Install (for players)

You need **The Spell Brigade on Steam (Windows)** and about five minutes. No programming tools required.

There are two parts: **BepInEx** (the mod loader — you only ever install this once, and other mods use it too) and the mod files (**`VisibilityMod.dll` plus its `System.Speech.dll` speech dependency**).

### Option A — with a mod manager (r2modman)

1. Install [r2modman](https://thunderstore.io/c/the-spell-brigade/p/ebkr/r2modman/) if you don't have it.
2. Open it, pick **The Spell Brigade**, and select your profile.
3. Install **BepInExPack IL2CPP** (by BepInEx) from the mod list.
4. Go to **Settings → Browse profile folder**.
5. Copy `VisibilityMod.dll` **and `System.Speech.dll`** into `BepInEx\plugins\VisibilityMod\` there (create the `VisibilityMod` folder yourself).
6. Launch with **Start modded**.

### Option B — manual install (no mod manager)

1. In Steam, right-click **The Spell Brigade → Manage → Browse local files**. Leave that folder open.
2. Download [BepInExPack IL2CPP](https://thunderstore.io/c/the-spell-brigade/p/BepInEx/BepInExPack_IL2CPP/) (the **Download** button) and open the zip.
3. Inside the zip, open the `BepInExPack` folder and copy **everything in it** (the `BepInEx` and `dotnet` folders, `winhttp.dll`, `doorstop_config.ini`, ...) into the game folder, next to `TheSpellBrigade.exe`.
4. Start the game once, then close it. The first launch can take a minute while BepInEx sets itself up.
5. Copy `VisibilityMod.dll` **and `System.Speech.dll`** into `BepInEx\plugins\VisibilityMod\` in the game folder (create the `VisibilityMod` folder yourself).
6. Launch the game as usual — the Steam **Play** button is fine.

### How to tell it's working

- A small console window titled **BepInEx ... TheSpellBrigade** opens alongside the game. That's the mod loader: minimize it, don't close it.
- In a run: enemies glow **red**, wizards **green**, pickups (health potions, scrolls/chests, magnets) **cycle through the rainbow**, pinging draws a **gold line** from your wizard to the ping, and objective markers get a **green line** while their icon is actually shown (at the screen edge or above the objective/hint).
- When a new objective starts, its name is read aloud through the default Windows audio output (for example, “Seal the Rift”).
- When level-up cards appear, hovering or navigating to a card reads its title and description through the default Windows audio output. Moving to another card interrupts the previous announcement; losing card focus stops it.
- **F9** toggles visual effects on/off.
- **F10** toggles all speech announcements (cards and objectives) independently of visual effects, and **F7** repeats the focused card.
- **F8** writes highlight, world-line and speech diagnostics to `BepInEx\LogOutput.log`, including objective pointer visibility state, installed speech voices, objective-start speech state and the text found on the current card.

### Changing colors or brightness

Open `BepInEx\config\maxhatfull.spellbrigade.visibilitymod.cfg` in Notepad (it's created the first time you run the game with the mod). Colors are HTML hex codes like `#FF00FF`; `Intensity` values are brightness (higher = brighter). Save the file and restart the game.

### Changing the speech voice

Speech announcements use the built-in Windows **SAPI** speech voices; Microsoft Narrator does not need to be running. Leave `Speech.Voice` empty to use the Windows default, or set it to an installed voice name such as `Microsoft Hazel Desktop` or `Microsoft Zira Desktop`. Press **F8** in game to log the exact names available on your PC. Some Narrator-only/natural voices are not exposed through SAPI.

`Speech.Rate` is a speaking-rate multiplier from `0.5` to `4`, defaulting to `4x`. It is applied through SSML prosody with SAPI's older logarithmic `Rate` property reset to neutral. The selected voice may clip the maximum rate—Microsoft's desktop voices commonly top out around 3x even when 4x is requested. `Speech.Volume` ranges from `0` to `100` and applies to all announcements. Objective-start announcements are boosted to 200% of that configured volume (2× amplitude) by scaling their synthesised PCM audio before playback; level-up card announcements stay at the configured volume. Set `Speech.AnnounceCardPosition` to `false` if you only want the card contents without a trailing “1 of 3.” Set `Speech.AnnounceObjectives` to `false` to keep card speech but skip objective-start announcements. Save the config and restart the game after changing the voice.

### Changing settings live with ConfigurationManager

With the IL2CPP version of [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases/latest) installed and working, press **F1** in game and find **Visibility Mod**. Speech rate and volume have sliders and take effect on the next announcement; voice selection still requires a restart.

**Compatibility note:** the current game build strips IMGUI methods needed by ConfigurationManager, causing `Method unstripping failed` errors when its window opens. This is a [known upstream IL2CPP limitation](https://github.com/BepInEx/BepInEx.ConfigurationManager/issues/79), not a Visibility Mod setting issue. Disable ConfigurationManager if this happens and edit the `.cfg` file directly.

### Turning it off / uninstalling

- Just objective-start announcements: set `Speech.AnnounceObjectives` to `false` in the config.
- All speech (cards and objectives): press **F10**, or set `Speech.Enabled` to `false` in the config.
- The whole mod: delete `VisibilityMod.dll` and `System.Speech.dll` from `BepInEx\plugins\VisibilityMod\`.
- All mods at once: rename `winhttp.dll` in the game folder to `winhttp.dll.disabled` (rename it back to re-enable).

### Good to know

- Windows only, built for the current Steam version of the game. If the game updates and something stops working, ask whoever shared the mod with you for a new build.
- It's purely local and only affects your own screen and audio — your friends don't need it installed for you to use it. Card speech observes UI focus and never selects or modifies an upgrade; objective speech only observes the objective-start event and never modifies the objective. As with any mod, use it in multiplayer at your own risk.

## Build it yourself (development)

Prerequisites: a .NET SDK, and BepInEx installed in your game folder with the game launched once. Set `SPELL_BRIGADE_DIR` to your game folder (see **Build details** below).

1. Build (this also installs the plugin into the game folder):
   ```powershell
   dotnet build src\VisibilityMod\VisibilityMod.csproj -c Debug
   ```
2. Launch The Spell Brigade (through Steam or `TheSpellBrigade.exe`) and start a run.
3. In game:
   - **F9** — toggle visual effects on/off.
   - **F10** — toggle speech announcements (cards and objectives) on/off.
   - **F7** — repeat the currently focused card.
   - **F8** — dump diagnostics to `BepInEx\LogOutput.log` (highlight tracking, world-line/ping/objective pointer state, installed speech voices, objective-start speech state, and current card labels).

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
| `Input.ToggleKey` / `Input.DumpKey` | `F9` / `F8` | Visual-effects toggle and diagnostics keys (InputSystem key names). |
| `Input.SpeechToggleKey` / `Input.SpeechRepeatKey` | `F10` / `F7` | Speech-announcements toggle (cards and objectives) and card-repeat keys. |
| `Speech.Enabled` | `true` | Master switch for speech announcements (focused level-up cards and objective starts) using Windows text-to-speech. |
| `Speech.AnnounceObjectives` | `true` | Read out the name of each objective when it starts. Requires `Speech.Enabled`. |
| `Speech.Voice` | empty | SAPI voice name; empty uses the Windows default. F8 logs available names. |
| `Speech.Rate` | `4` | Speaking-rate multiplier from `0.5x` to `4x` (the voice may cap the maximum). |
| `Speech.Volume` | `100` | Speech volume, from `0` to `100`. |
| `Speech.AnnounceCardPosition` | `true` | Announce the focused card's position after its contents (for example, `2 of 3`). |
| `PingLines.Enabled` | `true` | Draw a line from your wizard to active pings. |
| `PingLines.Color` | `#FFD700` | Ping line color (HTML color). |
| `PingLines.Intensity` | `1.5` | Ping line brightness multiplier. |
| `PingLines.Width` | `0.06` | Line width in metres. |
| `PingLines.SeeThroughWalls` | `true` | Draw ping lines over world geometry if the shader allows it. |
| `ObjectiveLines.Enabled` | `true` | Draw a line from your wizard to an objective marker (main objective, objective components, and hint markers) whenever its icon is shown at the screen edge or above the target. |
| `ObjectiveLines.Color` | `#00FFA2` | Objective line color (HTML color), matching the game's green pointer arrow tint. |
| `ObjectiveLines.Intensity` | `1.5` | Objective line brightness multiplier. |
| `ObjectiveLines.Width` | `0.06` | Line width in metres. |
| `ObjectiveLines.SeeThroughWalls` | `true` | Draw objective lines over world geometry if the shader allows it. |

## How it works

The mod never replaces or patches game assets; it works per-renderer at runtime with two strategies, chosen automatically from the shader of each character renderer:

1. **Emission (preferred):** many of the game's character shaders (e.g. `Shader Graphs/BakedVertexAnimation_Lit`) expose an HDR emission color (`_EmissionColor`, `_Emmision`, ...). The mod sets that color through a `MaterialPropertyBlock`, merged with the block the game itself writes (so hit-flash and animation properties are preserved). Emission is added on top of the normal shading — a genuinely additive highlight with no extra draw calls. If the shader has an emission map, it is overridden with white in the block so the highlight is not masked out.
2. **Additive overlay (fallback):** for shaders without emission, a duplicate `MeshRenderer`/`SkinnedMeshRenderer` is created as a child of the original, sharing the same mesh and (for skinned meshes) the same animated bones. Its material is either a clone of the original with `SrcBlend/DstBlend = One/One` (keeps shader-driven animation) or a URP unlit/particles material already present in the build, tinted red/green.

Only `MeshRenderer` and `SkinnedMeshRenderer` are considered, so particles, trails, beams and other VFX are left alone. For enemies and allies the mod prefers the game's own `HitEffectVisualizer.flashableRenderers` list (exactly the body renderers the game flashes on hit), which keeps ability/attack meshes out of the highlight. As extra safety, `Effects`/`VFX` subtrees are excluded and **additive overlays are never created for transparent materials** — duplicating large translucent VFX (e.g. the toad boss's pull cone) additively would wash out the screen.

**Discovery:** enemies come from the game's own `Enemy.AllEnemies` static list, using `Enemy.visualsRoot` when present; allies are found via `PlayerMotor` components (skipped for the local player if `HighlightLocalPlayer` is off); health potions via `HealthPickup` components, highlighting only their `Visual` subtree (the bottle + fluid) rather than the ground circle/respawn effects; scrolls via `ArtifactChestWithPickup` (chests) plus standalone `ArtifactPickUp` scroll models that aren't part of a chest; magnets via `MagnetPickup`, highlighting the `Magnet_ROOT` model (core + rim). Chests that are also enemies (cursed/mimic chests) keep the red enemy highlight instead of cyan. New spawns are picked up by a rescan every `RescanInterval` seconds; dead characters, collected potions and scene changes are pruned automatically.

Note: the game's own hit-flash briefly overrides the highlight when something takes damage; the highlight returns on the next frame. That's the game's damage feedback, not the mod turning off.

**Rainbow pickups:** health potions, scrolls and magnets cycle their highlight hue once per `Rainbow.CycleDuration` seconds (default 1s, Mario-star style). All rainbow pickups share one hue per frame, so they shift together. The configured pickup color still supplies saturation and brightness, and each kind can be switched back to a fixed color independently in the `Rainbow` section.

**World lines:** a shared `WorldLineController` draws configurable additive, camera-facing world-space `LineRenderer`s from the local wizard's chest to any transform registered by a line source. Each source only tracks its targets and supplies a style (color, intensity, width, see-through, endpoint offsets); the controller handles local-player lookup, materials and renderer lifecycle for all of them.

- **Pings:** a Harmony postfix on `PingPerformer.PerformPing` reports every ping (object pings and ground/location pings, on all clients) together with the game's own ping visibility duration. Lines target the ping's `pingableTransform` (or the ping object's position) and follow moving targets and your own movement. Re-pinging the same object extends the existing line; lines disappear when the ping expires, is deactivated, or its target is destroyed.
- **Objective markers:** Harmony postfixes on `ScreenPointerManager.StartPointingTowardsObjective`, `StartPointingTowardsObjectiveComponent`, `StartHintPointingTowardsObjectiveComponent` and `StopPointing` observe the game's own markers for the main objective, objective components (pushable balls, herding targets, destructible statues, ...), and hint pointers shown when a component needs attention (e.g. out of its zone). The source resolves each tracked target's `ScreenPointer` from the game's `activePointers` dictionary (with a cached/scene fallback) and only draws a line while that pointer is active, enabled and its `IsShown` animation parameter is true (falling back to `wasShown` if no animator is present), so pointers whose icon is hidden — such as on-screen targets with no above-target marker — do not reveal the target. The line follows the pointer's `Transform` until the marker stops. Only one pointer per target exists at a time, so a hint pointer replacing a regular one shares the same line.

**Level-up card speech:** Harmony postfixes observe `StoreCard.StartHighlight`—the same focus state that enlarges a card for mouse, keyboard, or controller navigation—and `StopHighlight` cancels speech when focus is lost. Native IL2CPP casts identify the concrete card type so only its actual labels are read, excluding stat tooltips. Improvement announcements follow this order where applicable: spell/talent name, talent or improvement title, spell level, rarity, description, then `x of y` (with no `Upgrade` prefix). Spell names are looked up through the game's localization database using `SpellName_{SpellType}` (for example, `SpellName_Slash` → “Talon Slash”), so spell improvement, infusion and variant cards include the spell name; spell levels come directly from the card's `IProvideSpellInformation.GetLevel(SpellType)`, the same authoritative provider used by card setup. Other card types can announce their card name first. Duplicate text is removed, so a card whose own title already equals the spell name doesn't repeat it. The mod reads localized TextMeshPro `text` properties, strips rich-text formatting, then speaks asynchronously through Windows SAPI (`System.Speech`) using an SSML prosody rate multiplier. Focusing another card interrupts the previous announcement. No OCR, screen capture, game input injection, upgrade modification, or network traffic is involved.

**Objective-start speech:** a Harmony postfix on `ObjectiveDirector.NotifyObjectiveStarted` observes the game's own objective-start notification—the same event used by the objective pop-up and objective details UI. It asks the active objective for its name term (`IAmObjective.GetNameTerm()`, falling back to `ObjectiveConfiguration.NameEntry` when needed), resolves that term in the game's `Localization_Strings` table for the current language, and speaks the resulting name through the same shared `WindowsSpeechService` as card speech. For these announcements the synthesised phrase is rendered to an in-memory WAV at the configured volume, its PCM samples are doubled (200% amplitude, clamped to avoid distortion), and the audio is played through the Windows waveform audio API (`winmm` `PlaySound`). Level-up card announcements continue to use direct asynchronous SAPI playback at the configured volume unchanged. A newer announcement interrupts the previous one, and the raw term plus resolved name are logged for diagnostics. The patch only reads the objective and never changes game state.

### Run tests

```powershell
dotnet test tests\VisibilityMod.Tests\VisibilityMod.Tests.csproj
```

The highlight feature follows a ports-and-adapters split: `src/VisibilityMod.Core/` owns the lifecycle, strategy decisions, discovery sources, material rules and runtime loop with no Unity/game refs; the mod's `Adapters/` classes implement small engine/game ports (`IHighlightRenderer`, `IHighlightMaterial`, `IHighlightCandidateFinder`, etc.). The same core source files are compiled into `VisibilityMod.dll` so there is still only one deployed mod assembly.

### Project layout

```
src/VisibilityMod.Core/             # plain .NET core shared with the tests (no Unity/game refs)
  ColorRgba.cs, HtmlColor.cs        # color model + config color parsing
  EnumParsing.cs                    # config key parsing with fallback
  HighlightMath.cs                  # rainbow/HSV math + intensity scaling
  Highlights/
    HighlightSettings.cs            # config snapshot read from BepInEx at the boundary
    HighlightRuntime.cs             # rescan loop, per-frame apply, enabled state, diagnostics
    IHighlightEnvironment.cs, IHighlightLog.cs
    IHighlightSource.cs, HighlightSourceBase.cs, HighlightSource.cs
    IHighlightTarget.cs, HighlightTargetList.cs, HighlightTarget.cs
    IHighlightCandidate.cs, IHighlightCandidateFinder.cs
    IHighlightRenderer.cs, IHighlightMaterial.cs, IHighlightPropertyBlock.cs,
    IHighlightTexture.cs, IHighlightRenderResources.cs
    HighlightMaterialHelper.cs      # additive/blend/tint/emission material rules
    Sources/
      CharacterHighlightSources.cs  # enemies, allies
      PickupHighlightSources.cs     # health potions, scrolls/chests, magnets
tests/VisibilityMod.Tests/          # xUnit tests for VisibilityMod.Core
src/VisibilityMod/
  VisibilityMod.csproj              # net6.0, references BepInEx core + interop assemblies from the game dir
  PluginInfo.cs                     # GUID / name / version
  Plugin.cs                         # entry point: config, IL2CPP injection, controller GameObjects
  ModConfig.cs                      # BepInEx config entries + HighlightSettings snapshot
  Highlights/                       # namespace VisibilityMod.Highlights
    HighlightController.cs          # thin MonoBehaviour wrapper: lifecycle, F9 toggle, config sync
    HighlightMaterials.cs           # thin Material convenience wrapper for world lines
    Adapters/                       # thin adapters over Unity/game APIs
      Discovery/                    # namespace VisibilityMod.Highlights.Adapters.Discovery
        HighlightCandidate.cs       # Component/Transform -> IHighlightCandidate
        EnemyFinder.cs              # Enemy.AllEnemies -> IHighlightCandidateFinder
        AllyFinder.cs               # PlayerMotor query -> IHighlightCandidateFinder
        HealthPotionFinder.cs       # HealthPickup query -> IHighlightCandidateFinder
        ScrollFinder.cs             # chest/scroll queries -> IHighlightCandidateFinder
        MagnetFinder.cs             # MagnetPickup query -> IHighlightCandidateFinder
      UnityHighlightRenderer.cs     # Renderer, overlay creation, property blocks
      UnityHighlightMaterial.cs     # Material, property blocks, additive shader resources
      UnityHighlightEnvironment.cs  # time and frame count
      BepInExHighlightLog.cs        # logging port -> Plugin.Log
  Diagnostics/                      # namespace VisibilityMod.Diagnostics
    DiagnosticsController.cs        # mod-level F8 dispatch to highlight/line/speech diagnostics
  Lines/                            # namespace VisibilityMod.Lines (shared world-line renderer)
    WorldLineController.cs          # injected MonoBehaviour: local player, materials, LineRenderer updates
    LineSource.cs                   # base target tracking + style/enable/lifecycle plumbing
    LineTarget.cs                   # one tracked draw target and its LineRenderer
    LineStyle.cs                    # color/intensity/width/see-through/endpoint offsets
    Sources/
      PingLineSource.cs             # active pings (expiry, re-ping extension)
      ObjectiveLineSource.cs        # active objective markers, gated on shown ScreenPointer icons
    Patches/
      PerformPingPatch.cs           # Harmony postfix on PingPerformer.PerformPing
      ObjectivePointerPatches.cs    # Harmony postfixes on ScreenPointerManager objective pointer calls
  Speech/                           # namespace VisibilityMod.Speech
    CardSpeechController.cs         # focus state, hotkeys, card text extraction and announcements
    StoreCardSpeechPatch.cs         # Harmony postfixes for card focus/highlight callbacks
    ObjectiveSpeech.cs              # objective-start name extraction, localization and announcement
    ObjectiveSpeechPatch.cs         # Harmony postfix on ObjectiveDirector.NotifyObjectiveStarted
    SpeechOutput.cs                 # shared WindowsSpeechService instance for all announcements
    SpeechText.cs                   # shared rich-text/whitespace cleanup for spoken text
    WindowsSpeechService.cs         # lazy Windows SAPI initialisation, SSML prosody and asynchronous speech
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

The build copies `VisibilityMod.dll`, its `.pdb`, and the Windows runtime `System.Speech.dll` to `<GameDir>\BepInEx\plugins\VisibilityMod\`. **Close the game before building** — a running game locks the plugin DLL and the deploy step will fail.

Two IL2CPP quirks worth knowing: `BasePlugin` lives in `BepInEx.Unity.IL2CPP`, and `<Nullable>` must stay `disable`d because of the `Il2Cppmscorlib` reference.

## Status

- BepInEx installed; plugin loads, config file is generated, and the injected controller's update loop runs (verified via logs).
- Highlight discovery/emission/overlay logic implemented and **verified working in a solo run** (red enemies, green wizards).
- Highlights are re-applied in `RenderPipelineManager.beginCameraRendering` (after all game scripts have run for the frame) so game scripts that rewrite `MaterialPropertyBlock`s later in the frame can't make the highlight flicker; `LateUpdate` remains as a fallback. Material/renderer swaps on a character trigger a strategy rebuild.
- Level-up card speech is **verified working in the live card UI**, including v0.4.0's localized spell names (`SpellName_{SpellType}`), authoritative spell levels from `GetLevel(SpellType)`, and true SSML prosody rate multiplier. Offline SAPI checks show the default `4x` setting speaks roughly 2.7× faster than the neutral rate and reaches the Microsoft desktop voice's maximum speed.
- Objective-start speech is **verified working in-game**: Harmony postfix on `ObjectiveDirector.NotifyObjectiveStarted`, name resolved from `IAmObjective.GetNameTerm()` via `Localization_Strings`, and played at 200% volume (2× PCM gain through `winmm` `PlaySound`) so it is clearly louder than level-up card announcements.
- Objective marker lines (main objective, objective components, and hint pointers) are **verified working** through the shared line system: lines follow the objective/hint marker only while the game's `ScreenPointer` icon is actually shown (at the screen edge or above the target).
- ConfigurationManager IL2CPP is installed but disabled locally because this game build strips IMGUI methods it needs, causing `Method unstripping failed` error spam. Edit the `.cfg` file directly instead.
- **Next:** optionally package for Thunderstore; no speech refactor is currently needed.

## Disclaimer

This mod was written with **AI assistance** (an AI coding agent), with human direction and in-game testing. It is provided **as-is, without warranty of any kind** — expect rough edges and use it at your own risk, especially in multiplayer. Game updates may break it. It is not affiliated with or endorsed by BoltBlasterGames; The Spell Brigade and all related assets belong to their respective owners.
