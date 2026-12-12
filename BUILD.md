# Build Stage Tour Rebinding 1.0.0

Use a local Windows x64 copy of Stage Tour build 27266962 with BepInEx 6.0.0-be.793 for Unity IL2CPP. Run it once to create the interop assemblies, then exit. The build reads references from the game's `dotnet`, `BepInEx\core` and `BepInEx\interop` directories. No game or loader binaries are included.

## Compile

Use PowerShell from the extracted source directory with the .NET SDK on PATH. The reference build uses SDK 9.0.304 and C# 11. Supply the directory that contains `StageTour.exe` when prompted.

```powershell
$game = Read-Host 'Stage Tour game directory'
.\Runtime\Build.ps1 -GameRoot $game
```

The script uses the SDK's Roslyn compiler and writes `Runtime\StageTourRebinding.dll`. To install it, place that file under `BepInEx\plugins\StageTourRebinding` in the game directory with the game closed. The plugin checks the game's IL2CPP metadata on startup. Review the input maps and menu integration before targeting another version.

## Verify in the game

1. Start with a keyboard player. Open Settings and hover over **Controls**, **Audio** and **Controls** again. Check the highlighted tab and its pane before clicking.
2. Match the keyboard scheme and select **Guitar · Lead & Groove**. Preview **Z X C V B**, open Green fret and cancel listening. Apply the preset. Confirm that menu navigation still uses the original inputs.
3. Relaunch the game and check that the frets and strums persisted. Under **Manage layouts**, confirm **Reset all controls** to restore the defaults.

## Artwork

`Art\draw_pick.py` renders the RM pick with Python 3.12 and Pillow 13. Running it writes a 256 px package icon, 1024 px master and multi-size Windows icon beside the script. The runtime has no Python dependency.

## Package a tested build

Keep the plugin version in `Runtime/Plugin.cs`, the package version in `manifest.json` and the documentation in sync. Use Python 3.12 to package the tested DLL after compiling it.

```powershell
py -3.12 .\package_release.py --plugin .\Runtime\StageTourRebinding.dll
```

The script checks the manifest, icon, embedded version and attribution, then verifies the contents of the Windows and source ZIPs in `release`. The Windows ZIP doubles as the Thunderstore package. It contains the plugin, manifest, icon, README and licence. BepInEx is installed separately.
