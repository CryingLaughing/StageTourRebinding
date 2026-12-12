<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/icon.png" align="right" width="104" alt="Orange RM guitar pick">

# STAGE TOUR Rebinding

[Download for Windows](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) · [Report a problem](https://github.com/CryingLaughing/StageTourRebinding/issues) · [Build from source](https://github.com/CryingLaughing/StageTourRebinding/blob/main/BUILD.md)

Change your keyboard, controller, guitar, drum and MIDI bindings in **Settings → Controls**. Keep your menu buttons familiar while changing the frets, strums, pads or lanes you use in songs.

**Free for noncommercial community use.** You can use, modify and share the mod with attribution to [CryingLaughing](https://github.com/CryingLaughing). Keep the [licence and required notices](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE) with your copy.

![Controls selected in the STAGE TOUR Settings menu](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Controls.jpg)

## Install on Windows

Version 1.0.0 targets **STAGE TOUR Steam build 27266962** on Windows x64. The mod checks the game’s IL2CPP metadata at launch and stays inactive if it differs from the supported build.

1. Close the game. In your Steam Library, right-click **STAGE TOUR → Manage → Browse local files**.
2. If needed, install [BepInEx build #793](https://builds.bepinex.dev/projects/bepinex_be) for **Unity IL2CPP, Windows x64** beside `StageTour.exe`. Launch the game once and close it.
3. Download **StageTourRebinding-1.0.0-win-x64.zip** from [Releases](https://github.com/CryingLaughing/StageTourRebinding/releases/latest). Copy the ZIP’s `BepInEx` folder into the game folder, merging it with the one already there.
4. Launch STAGE TOUR and open **Settings → Controls**. Match **Control scheme** to your player profile, choose a **Game mode**, then open **Edit bindings** or **Presets**. Select **Apply changes** to save.

## Try a layout

| Scheme | Game mode | Preset |
| --- | --- | --- |
| Keyboard | Guitar · Lead & Groove | Z X C V B, arrow keys to strum, Space for Stage Power |
| Keyboard | Arcade · 5 lanes | D F J K L, or S D F/J K L with either hand on yellow |
| Controller · Default or Classic | Arcade · 5 lanes | PS2 shoulder layout with orange on A / Cross |

![Preview of the five-lane PS2 preset showing Xbox and PlayStation button names](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Classic.jpg)

Use **Add alternate** to keep the current input, or **Bind in order** to set up a whole row of frets or pads. **Manage layouts** lets you review shared inputs and save three complete layouts. Players using the same scheme share its bindings.

## Recovery and support

If you lose access to the menus, close the game and rename `BepInEx\config\StageTourRebinding\Active.json`. Restart to use the original bindings. To uninstall, remove `BepInEx\plugins\StageTourRebinding` with the game closed.

The game must recognise your device and receive distinct inputs. Testing covered in-game menu navigation, keyboard binding changes, persistence and reset. Physical instruments and full-song play remain unverified. When [reporting an issue](https://github.com/CryingLaughing/StageTourRebinding/issues), include your game build, mod version, device, scheme, mode and the input you tried.

## Credits and licence

This community mod adapts the Settings integration and Fret Pick artwork from [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs). Custom Songs is optional. See the included PolyForm Noncommercial License 1.0.0 for terms and attribution.

Required Notice: Copyright (c) 2026 CryingLaughing and STAGE TOUR Rebinding contributors (https://github.com/CryingLaughing/StageTourRebinding)

Required Notice: Copyright (c) 2026 STAGE TOUR Custom Songs contributors (https://github.com/CryingLaughing/StageTourCustomSongs)
