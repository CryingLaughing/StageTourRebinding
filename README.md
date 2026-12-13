<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/icon.png" align="right" width="104" alt="Orange RM guitar pick">

# STAGE TOUR Rebinding

[Choose your download](#install-on-windows) · [Illustrated player guide](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/PlayerGuide.md) · [Report a problem](https://github.com/CryingLaughing/StageTourRebinding/issues) · [Build from source](https://github.com/CryingLaughing/StageTourRebinding/blob/main/BUILD.md)

Open **Settings → Controls → Control Configuration** to change your keyboard, controller, guitar or drum inputs. The mod restores STAGE TOUR’s built-in editor and connects the schemes you make there to the controls used in songs.

![Controls selected in Settings](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Controls.jpg)

## Install on Windows

Version **1.1.0** targets **STAGE TOUR build 27266962** on Windows x64. The plugin checks the supported game data at startup and stays inactive if the metadata differs.

Close STAGE TOUR. Right-click it in your Steam Library and choose **Manage → Browse local files**. Open the folder containing `StageTour.exe` and choose **one** download.

### Updating or already using Custom Songs

Use **MOD-ONLY** if you have Rebinding, Custom Songs or BepInEx 6.0.0-be.793 for Unity IL2CPP. Download **StageTourRebinding-1.1.0-MOD-ONLY-Update-win-x64.zip** from [Releases](https://github.com/CryingLaughing/StageTourRebinding/releases/latest). Drag the ZIP’s **BepInEx** folder into the game folder and merge the folders. Replace only the old Rebinding files. Keep your loader, settings and other plugins.

### First install on a clean game

Use **FULL** only if the game folder has no mod loader. If you see `BepInEx`, `winhttp.dll`, `doorstop_config.ini` or `dotnet`, check the [loader setup](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html) before proceeding. Never overwrite an existing loader.

**Before downloading FULL, you must read and agree to both Microsoft licences** for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

Once you agree, download **StageTourRebinding-1.1.0-FULL-First-Install-Includes-BepInEx-win-x64.zip** from [Releases](https://github.com/CryingLaughing/StageTourRebinding/releases/latest). Read `STAGE-TOUR-REBINDING-FIRST-INSTALL.txt` and extract the entire ZIP beside `StageTour.exe`. The loader is included. The matching `BepInEx-6.0.0-be.793-Library-Sources.zip` on the same release is for developers and redistributors.

For a separate loader installation on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip) and the [official guide](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html), then install **MOD-ONLY**.

### Start playing

Launch through Steam and allow extra time for the loader’s first run. Join with your device and open **Settings → Controls**. If the tab is missing, check that you have exactly one copy of `BepInEx\plugins\StageTourRebinding\StageTourRebinding.dll` under the folder containing `StageTour.exe`.

**Coming from v1.0?** The first time you run the new editor, compatible layouts appear under **Change Control Scheme** as **Imported** or **Layout 1–3** copies. Select the copy you want and go Back. The original files stay in place. If an older layout is missing, check `BepInEx\LogOutput.log` for an import warning.

## Change your first binding

The player badge shows who owns the device. On **Manually Select**, highlight a device to see its picture. When the editor opens, check the device and scheme at the top. The blue tab marks the active instrument or menu. The white outline shows what you can select next.

1. Join with your device. Open **Settings → Controls → Control Configuration**. Press a button on the device you want to edit, or use **Manually Select**.
2. Select **Change Control Scheme** and choose the layout you use. Choose **Edit Control Scheme → Create Copy** to keep the original intact. Give the copy a name you’ll recognise.
3. Choose **Guitar** for Lead or Groove. Highlight the key to the right of **Green Fret**, choose **Edit**, then press **Z**. Repeat for any other frets and strum directions. Menu buttons have their own section.
4. Go **Back** to Settings and check the active scheme. Open Quickplay and try your new controls in a song.

Select an action to add another input. Select an existing key or button to edit or remove just that assignment. If you choose a control that is already in use, you can cancel, keep both assignments or swap them when the two inputs can be exchanged. **Add New Scheme** starts with a blank layout. The mod restores any missing essential menu inputs when you leave.

![Guitar bindings in the original editor](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Bindings.jpg)

**Playing Arcade?** Four-lane and five-lane use separate action sets. In five-lane Arcade, check the alternate centre button too.

**Playing local co-op?** Choose the device belonging to the player you want to change. Give each person a separate copy if they use different layouts. Anyone selecting the same named scheme shares its assignments.

**Using MIDI drums?** Make sure STAGE TOUR can see your device. Choose the MIDI drum scheme and use the Drums action set. Hit the pad or pedal when the editor is listening. A note number identifies the trigger sent by the module. Two triggers sending the same number on the same device cannot be distinguished by this menu. Adding another binding to an action lets you keep more than one trigger for it.

## Reset, recovery and removal

- To return to the original layout, select the built-in scheme under **Change Control Scheme**. Keep your custom copy to try again later.
- To rename or reset a copy, select it and open **Change Control Scheme** again. **Reset current scheme** asks before restoring every action in the copy to its preset. **Edit Control Scheme → Delete** removes the copy for everyone who uses it.
- Custom schemes are stored in `BepInEx\config\StageTourRebinding\Schemes.json`. Keep a copy of the whole configuration folder if you move to another PC.
- If the saved file is unreadable, the mod tries the previous valid `.bak` file and keeps the damaged file for recovery. If neither file loads, your saved copies are left untouched. Close the game before restoring files.
- If you lose access to the menus, close the game and rename `BepInEx\config\StageTourRebinding` to `StageTourRebinding.saved`. This keeps your files available while you start again with the original layouts.
- To uninstall, switch back to an original scheme, close the game and remove only `BepInEx\plugins\StageTourRebinding`. Keep BepInEx in place if you use other mods.

## Support and licence

The game must recognise your device and receive its inputs. Rebinding cannot recover signals that never reach the game. When [reporting an issue](https://github.com/CryingLaughing/StageTourRebinding/issues), include the game build, mod version, device, scheme, action set and the assignment you tried.

This community mod adapts the Settings integration and Fret Pick artwork from [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs). Custom Songs is optional. Free for noncommercial community use with attribution to [CryingLaughing](https://github.com/CryingLaughing). Keep the [licence and required notices](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE) with your copy.
