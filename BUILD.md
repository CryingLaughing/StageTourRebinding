# Build STAGE TOUR Rebinding 1.2.0

Use the Windows x64 Steam build **27266962**, BepInEx **6.0.0-be.793** for Unity IL2CPP and the .NET SDK. The reference compiler is Roslyn from SDK 9.0.304 with C# 11. Launch the game once with the loader installed to generate its interop assemblies. Close it before building.

## Compile in PowerShell

```powershell
$game = Read-Host 'Folder containing StageTour.exe'
.\Runtime\Build.ps1 -GameRoot $game
```

The build reads references from `dotnet`, `BepInEx\core` and `BepInEx\interop` inside that game folder. It compiles only the C# files in `Runtime`. Copy `Runtime\StageTourRebinding.dll` to `BepInEx\plugins\StageTourRebinding\` to try the build. The plugin checks the IL2CPP metadata at startup. Review the native menu callbacks, input layouts and player lifecycle before supporting a different game version.

## Verify the build

Use a disposable test profile. Keep a copy of the original configuration and save files.

1. Open Settings, hover over Controls, then Audio, then Controls. The highlighted tab and its preview should move together. Confirm the tab, check that focus moves to Control Configuration and try both options with a mouse, keyboard and controller.
2. Open Control Configuration. Select Keyboard, copy its read-only scheme and give it a unique name. Change Guitar → Green Fret from 1 to Z. Check the displayed assignment, exit the editor and confirm that the player is using the copy. During a Quickplay song, check Green with both 1 and Z. The menu’s Confirm action has its own binding.
3. Exit the game fully. Launch again with the same player and repeat the Quickplay check. Select the original scheme and delete the copy. Relaunch to verify that 1 works again and the deleted entry stays gone.
4. Try a blank scheme, rename, add an alternate, remove an input, cancel listening, let it time out, and test duplicate names and conflicting bindings. Check that the original preset is intact and menu navigation remains available.
5. Repeat with two local players using different schemes. Test connecting and reconnecting each supported device. For MIDI, pair a kit, assign pads and pedals, then check simultaneous hits, repeats, light and heavy hits and note releases in a drum part.
6. Open Instrument Calibration. Rename a joined device, adjust its timing manually and test Cancel and Save timing. Check the guided test separately. Relaunch, swap players and confirm the timing follows the device. Test two indistinguishable devices with different timings by choosing a saved name and pressing a button on the matching device.
7. Compare the live engine’s `InputOffset.ToSeconds()` and the highway’s `InputOffsetSetting` with the expected milliseconds divided by 1,000. Check that saving 0 ms overrides a nonzero player value. Choose Use player timing and verify that the original value returns. Confirm the player’s saved calibration stays intact.
8. Review the loader and game logs. Keep device simulation and physical hardware observations separate in the release notes.

The four-player **All Star** Quickplay check used simulated devices. The engine and highway agreed for keyboard (37 ms), five-fret guitar (23 ms), Pro Drums using the player’s own setting (17 ms) and a MIDI kit paired to a gamepad (11 ms). The test verified the applied offsets and preserved the original profile values. It did not measure physical device latency.

## Package the mod

Use Python 3.12 from the source directory. Keep the version in `Runtime/Plugin.cs`, `manifest.json` and `README.md` consistent. Supply the same plugin binary used for the release checks.

```powershell
py -3.12 -B .\package_release.py --plugin .\Runtime\StageTourRebinding.dll --output .\release
py -3.12 -B .\verify_packages.py --plugin .\Runtime\StageTourRebinding.dll --output .\release
```

Use **MOD-ONLY** to update Rebinding or add it to an existing Custom Songs or BepInEx installation. It installs only under `BepInEx/plugins/StageTourRebinding`. The separate Thunderstore archive has its required metadata at the root. The source ZIP includes the editable code, build instructions, artwork, loader notices and packaging tools. These three ZIPs contain no game or loader binaries.

## Optional FULL package for clean installs

**Before downloading FULL, you must read and agree to both Microsoft licences** for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL. Review the [first-install and redistribution terms](docs/FirstInstall.txt) before packaging. Only use FULL in a game folder without an existing loader.

Save the original [BepInEx #793 Windows x64 Unity IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip) and `BepInEx-6.0.0-be.793-Library-Sources.zip` from the matching [Rebinding release](https://github.com/CryingLaughing/StageTourRebinding/releases) in a separate `inputs` directory. Leave both archives zipped. The loader SHA-256 is `5b63d7d0e92a2448ccd13b738ff95ff1cc1026c6d718555d4df8e6c824953ac4`.

```powershell
$options = @(
    '--plugin', '.\Runtime\StageTourRebinding.dll',
    '--output', '.\release',
    '--loader', '.\inputs\BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip',
    '--library-sources', '.\inputs\BepInEx-6.0.0-be.793-Library-Sources.zip'
)
py -3.12 -B .\package_release.py @options
py -3.12 -B .\verify_packages.py @options
```

These commands run offline. They build and check all five archives, including the FULL ZIP and its companion library sources. The FULL ZIP preserves the original loader files, adds the same MOD-ONLY payload and includes `STAGE-TOUR-REBINDING-FIRST-INSTALL.txt` and `BepInEx/Notices/StageTourLoader/`. The companion provides build instructions and a checksum list for the source files. Distribute it on the same release as FULL. Keep both Microsoft licence links and the requirement to agree to both terms visible before the FULL download.

## Artwork

`Art/draw_pick.py` uses Python 3.12 and Pillow 13 to render the RM pick at 256 and 1024 pixels and as a Windows icon. The plugin has no Python dependency.
