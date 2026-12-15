# Spell Brigade Visibility Mod

A mod for **The Spell Brigade** targeting the copy installed on this machine.

## Environment (local)

| Item | Value |
| --- | --- |
| Game install | `E:\SteamLibrary\steamapps\common\The Spell Brigade` |
| Steam AppID | `2904000` |
| Steam buildid | `27205166` |
| Executable | `TheSpellBrigade.exe` (`TheSpellBrigade_Data\app.info`: `BoltBlasterGames` / `TheSpellBrigade`) |
| Engine | Unity `6000.0.74f1` (Unity 6) |
| Scripting backend | IL2CPP (`GameAssembly.dll`, `TheSpellBrigade_Data\il2cpp_data\Metadata\global-metadata.dat`) |
| Custom Unity player | `UnityPlayer.dll` |
| Online services | Epic Online Services (`EOSBootstrapper.exe`, `EOSBootstrapper.ini`) |
| Mod loader installed? | None found yet (no BepInEx / MelonLoader / doorstop files in the game folder) |

### Toolchain

- `git` 2.50.1 on PATH.
- No system-wide .NET SDK on PATH. JetBrains Rider 2026.3 bundles one at:
  `C:\Program Files\JetBrains\JetBrains Rider 2026.3.0.2\lib\ReSharperHost\windows-x64\dotnet\dotnet.exe` (.NET SDK `10.0.403`).
- A Visual Studio 2019 Build Tools install is also present (`C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools`).

## Status

Repo initialized. Next step: choose the mod loader (e.g. BepInEx 6 IL2CPP bleeding-edge or MelonLoader) and scaffold the mod project.
