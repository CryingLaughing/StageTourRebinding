# <img align="absmiddle" width="56" src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/icon.png" alt="Orange RM guitar pick"> STAGE TOUR Rebinding

Remap your keyboard, controller, guitar, drum kit or MIDI pads in **Settings → Controls** and save a layout for each player.

[Player guide](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/PlayerGuide.md) · [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3855372559) · [Report a bug](https://github.com/CryingLaughing/StageTourRebinding/issues) · [Latest release](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)

## Install on Windows

**Rebinding 1.1.0** · Steam build `27266962` · Windows x64 · Choose **one ZIP**.

**Before downloading FULL**, read the [first-install terms](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/FirstInstall.txt). You must read and agree to both Microsoft licences for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

| First mod on a clean game | Adding or updating Rebinding |
| :---: | :---: |
| [<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Download-FULL.png" width="208" alt="Download FULL ZIP">](https://github.com/CryingLaughing/StageTourRebinding/releases/download/v1.1.0/StageTourRebinding-1.1.0-FULL-First-Install-Includes-BepInEx-win-x64.zip) | [<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Download-MOD-ONLY.png" width="208" alt="Download MOD-ONLY ZIP">](https://github.com/CryingLaughing/StageTourRebinding/releases/download/v1.1.0/StageTourRebinding-1.1.0-MOD-ONLY-Update-win-x64.zip) |
| **FULL** includes Rebinding and BepInEx. Use it only if you have no mod loader. | **MOD-ONLY** is for anyone with [Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs), Rebinding or compatible BepInEx already installed. |

1. Close STAGE TOUR. In Steam, right-click the game and choose **Manage → Browse local files**. Find `StageTour.exe`.
2. Drag the contents of the ZIP into that folder. For **MOD-ONLY**, merge the `BepInEx` folders and replace only matching Rebinding files. Keep your settings and other plugins.
3. Launch through Steam and join with your usual device. The first launch can take a little longer. Open **Settings → Controls → Control Configuration**.

**Using both mods?** Rebinding and [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs) share one loader. Install FULL once, then use the other mod’s MOD-ONLY ZIP. Each mod keeps its files in its own plugin folder.

<details>
<summary><strong>Check an existing loader or install BepInEx separately</strong></summary>

The tested loader is **BepInEx 6.0.0-be.793** for Unity IL2CPP on Windows x64. If you see `BepInEx`, `winhttp.dll`, `doorstop_config.ini` or `dotnet` and are unsure what’s installed, check the [loader setup](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html) before proceeding. Never overwrite an existing loader.

For a separate installation on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), follow the [BepInEx instructions](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html), then add MOD-ONLY. Skip this if you used FULL.

</details>

## Change your first binding

**1. Check your player.** Highlight **Controls** in Settings to see your device, instrument, active scheme and a preview of your assignments. Open **Control Configuration** to edit them.

![Settings with Controls highlighted, showing the keyboard layout for Player 1](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Controls.jpg)

**2. Copy your layout.** Press a button on your device or choose **Manually Select**. Under **Change Control Scheme**, choose your usual layout. Select **Edit Control Scheme → Create Copy** and name it. The original stays available.

**3. Move Green Fret from 1 to Z.** On a keyboard, choose **Guitar**, highlight the key on the right of **Green Fret**, select **Edit** and press <kbd>Z</kbd>. Select the action on the left if you want to add a second key instead.

![Control Bindings editor with Guitar selected and Green Fret bound to Z in the Encore scheme](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Bindings.jpg)

**4. Check it in a song.** Go **Back** and confirm the scheme name. Try the new key in Quickplay, restart the game and join again. In our test, the keyboard kept the **Encore** scheme after restart. <kbd>Z</kbd> played Green Fret and <kbd>1</kbd> no longer triggered it.

### More ways to play

- **Guitar and Arcade** · Lead and Groove share Guitar controls. Four-lane and five-lane Arcade have separate assignments. Use **Menu** to change navigation.
- **Conflicts** · If a key is already in use, cancel, keep both assignments or swap them when offered. Select an existing key to edit or remove just that input.
- **Local co-op** · Give each player a separate copy for different controls. Players using the same named scheme share its bindings.
- **MIDI drums** · Choose the MIDI drum scheme, make a copy and open **Drums**. Edit the assignment and strike the pad or pedal. The number identifies the note your module sends. If two triggers send the same note on the same port, assign them different notes on the module first.

| Two players, two layouts | Multiple MIDI notes for Red Drum |
| :---: | :---: |
| [![Keyboard and gamepad players using different schemes](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Two-players.png)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Two-players.png) | [![Red Drum with multiple note assignments, including note 60](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/MIDI.png)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/MIDI.png) |

STAGE TOUR must recognise the device and receive its inputs. Check **Manually Select** if a device is missing. Testing used simulated inputs in Quickplay. Physical instrument compatibility depends on the signals your hardware sends.

## Reset, recovery and removal

- **Switch back** by choosing the original layout under **Change Control Scheme**. To reset a copy, select it, reopen **Change Control Scheme** and choose **Reset current scheme**. This restores every action in that copy.
- **Back up your layouts** by copying `BepInEx\config\StageTourRebinding` with the game closed. The mod stores your schemes in `Schemes.json` and tries the previous valid `.bak` file if a save is unreadable.
- **Can’t navigate?** Close the game and rename the configuration folder to `StageTourRebinding.saved`. This preserves your files while you return to the original layouts.
- **Controls missing?** Check for exactly one `BepInEx\plugins\StageTourRebinding\StageTourRebinding.dll` under the game folder. The plugin stays inactive if game metadata differs from the supported build.
- **Uninstall** by switching back to an original scheme, closing the game and removing only `BepInEx\plugins\StageTourRebinding`. Keep the shared loader for other mods and the configuration folder for your saved layouts.

## Support and licence

[Open a GitHub issue](https://github.com/CryingLaughing/StageTourRebinding/issues) with your game build, mod version, device model, scheme, action set, original input, replacement input and what happened in a song. For MIDI drums, include the note number shown when you hit the pad.

This unofficial community mod adapts the Settings integration and Fret Pick artwork from [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs). It is free for noncommercial use with attribution to [CryingLaughing](https://github.com/CryingLaughing). Keep the [licence and required notices](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE) with your copy.

[Build from source](https://github.com/CryingLaughing/StageTourRebinding/blob/main/BUILD.md) · [Loader notices](https://github.com/CryingLaughing/StageTourRebinding/tree/main/LoaderNotices) · [Mod and loader sources](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)
