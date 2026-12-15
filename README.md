# Spell Brigade Visibility Mod

A mod for **The Spell Brigade** that adds an additive **red highlight to enemies** and an additive **green highlight to allies**.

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

Installed from the Thunderstore **BepInExPack IL2CPP 6.0.788** pack into the game folder:

- `winhttp.dll`, `.doorstop_version`, `doorstop_config.ini`
- `dotnet/` (bundled .NET 6 runtime)
- `BepInEx/` (core, config, patchers, plugins)
- `changelog.txt` (from the pack)

The game was launched once so BepInEx could generate the interop assemblies into `BepInEx/interop/` (179 DLLs) and Unity base libs into `BepInEx/unity-libs/`. These live in the game folder and are not tracked in git.

Notes:
- The game's own code lives in the generated **`BepInEx/interop/Runtime.dll`** (global namespace; `Assembly-CSharp.dll` only has a few helper types). Relevant-looking classes seen so far: `Enemy`, `HealthContainer`, `EnemyHealthContainer`, `CharacterSelectionResolver`, ...
- `BepInEx/LogOutput.log` is written on each launch (includes Unity log lines).

### Toolchain

- `git` 2.50.1 on PATH.
- No system-wide .NET SDK on PATH. JetBrains Rider 2026.3 bundles one at:
  `C:\Program Files\JetBrains\JetBrains Rider 2026.3.0.2\lib\ReSharperHost\windows-x64\dotnet\dotnet.exe` (.NET SDK `10.0.403`).
- `ilspycmd` is installed at `%TEMP%\opencode\tools\ilspycmd.cmd` for decompiling/inspecting the interop assemblies (run with `DOTNET_ROOT` pointing at Rider's dotnet).

## Repo layout

```
src/VisibilityMod/
  VisibilityMod.csproj   # net6.0, references BepInEx core + interop assemblies from the game dir
  PluginInfo.cs          # GUID / name / version
  Plugin.cs              # BepInEx IL2CPP plugin entry point
```

## Build & deploy

```powershell
$dotnet = "C:\Program Files\JetBrains\JetBrains Rider 2026.3.0.2\lib\ReSharperHost\windows-x64\dotnet\dotnet.exe"
& $dotnet build src\VisibilityMod\VisibilityMod.csproj -c Debug
```

The build automatically copies `VisibilityMod.dll` + `.pdb` to `<GameDir>\BepInEx\plugins\VisibilityMod\`.
`GameDir` defaults to the install path above; override with `-p:GameDir=...` or the `SPELL_BRIGADE_DIR` environment variable.

Launch the game and check `BepInEx\LogOutput.log` for `[Info :Visibility Mod] Visibility Mod v0.1.0 loaded.`

## Status

- BepInEx installed and verified working (plugin loads in-game).
- Mod project scaffolded with a minimal `BasePlugin`; highlight rendering not yet implemented.
- Next: identify enemy/ally character components in `Runtime.dll` and add an additive render pass (URP) drawing tracked renderers in red/green.
