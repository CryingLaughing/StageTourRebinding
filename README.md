# ![STAGE TOUR Rebinding](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/rebinding.png)

Customise your controls in **Settings → Controls**. Save a layout for each player and fine-tune the timing of each instrument without editing configuration files.

[**Rebinding on Thunderstore**](https://thunderstore.io/c/stage-tour/p/CryingLaughing/StageTourRebinding/) · [**Nexus Mods**](https://www.nexusmods.com/stagetour/mods/17) · [Player guide](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/PlayerGuide.md) · [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3855372559) · [Report a bug](https://github.com/CryingLaughing/StageTourRebinding/issues) · [GitHub release](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)

## Features

- **In-game editing** — Change bindings in **Settings → Controls** using the game’s own menus.
- **Devices** — Choose a keyboard, controller, guitar, drum kit or MIDI pads.
- **Live previews** — Highlight an action set to see its controls. Select it to start editing. The editor keeps your place after a change.
- **Default schemes** — Choose a starting layout for new players or a specific device. Each player’s saved choice takes priority.
- **Custom layouts** — Copy a preset, name your layout and switch back to the original whenever you like.
- **Local multiplayer** — Give each player a separate layout so changing one player’s controls leaves the others alone.
- **Multiple inputs** — Use **Add New Binding** to assign another key, button or pad to the same action.
- **Conflicting inputs** — Edit or remove a binding, keep both assignments or swap them when available.
- **Separate controls** — Lead and Groove share a Guitar layout. Set up Drums, each Arcade layout and menu navigation separately.
- **MIDI drums** — Strike a pad or press a pedal to bind it. Several MIDI notes can trigger the same drum.
- **Instrument calibration** — Run the guided test or adjust timing manually in 1 ms steps. The saved timing follows the instrument between players.
- **Quickplay adjustments** — Fine-tune timing between songs in **Player’s Settings → Advanced Settings**.
- **Instrument names** — Give each device a name you’ll recognise when selecting it.
- **Identical devices** — Use **Match now** to tell two matching instruments apart when they need different timings.
- **Saved settings** — Keep your layouts, instrument names and timing adjustments between sessions.

## Install on Windows

**Rebinding 1.4.0** supports STAGE TOUR on Steam for Windows x64, builds **27382270** and **27266962**.

A red warning above the main menu names any mod that hasn’t been tested on your game version. Custom Songs and Rebinding share one warning when both are untested. The mods still try to load. If something stops working after a game update, check for a mod update.

Use **r2modman** to install and update Rebinding without copying files into the game folder. Already installed mods by hand? [Use the manual instructions](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/PlayerGuide.md#manual-install-from-github-or-nexus-mods) to avoid loading a second copy.

1. Close STAGE TOUR. On [r2modman by ebkr](https://thunderstore.io/package/ebkr/r2modman/), choose **Download**. Open the ZIP and run **r2modman Setup**. The **Risk of Rain 2** page hosts the manager for all supported games.
2. Open r2modman and let the game list load. Search for **STAGE TOUR** and choose **Select game**. If asked, choose **Steam → Select platform**.
3. Choose **Default → Select** or open your usual profile. A profile is the set of mods you play with.
4. Open **Online** and search for **StageTourRebinding** by **CryingLaughing**. Choose **Download**, leave the latest version selected and click **Download with dependencies**. r2modman installs the required BepInEx loader for you.
5. Choose **Start modded** in r2modman each time you play. Join with your device and open **Settings → Controls** in the game.

**To update**, close the game and open the same profile. Under **Installed**, expand **StageTourRebinding**. If **Update** appears, choose it, then **Download with dependencies**. Use **Update all** only if you want to update every mod in that profile.

**Want both mods?** Install [Custom Songs](https://thunderstore.io/c/stage-tour/p/CryingLaughing/StageTourCustomSongs/) in the same profile. They share one loader.

<details>
<summary><strong>Manual installation and updates from GitHub or Nexus Mods</strong></summary>

If you installed Rebinding manually, update with **MOD-ONLY**. Your saved layouts, instrument names and timings stay in place.

**Before downloading FULL**, read the [first-install terms](https://github.com/CryingLaughing/StageTourRebinding/blob/main/docs/FirstInstall.txt). You must read and agree to both Microsoft licences for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

On [Nexus Mods](https://www.nexusmods.com/stagetour/mods/17?tab=files), the main **Manual** button downloads **FULL**. If you already have BepInEx, open **Files** and choose **MOD-ONLY**. The GitHub links below offer the same two ZIPs.

| First mod on a clean game | Adding or updating Rebinding |
| :---: | :---: |
| [<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Download-FULL.png" width="208" alt="Download FULL ZIP">](https://github.com/CryingLaughing/StageTourRebinding/releases/download/v1.4.0/StageTourRebinding-1.4.0-FULL-First-Install-Includes-BepInEx-win-x64.zip) | [<img src="https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Download-MOD-ONLY.png" width="208" alt="Download MOD-ONLY ZIP">](https://github.com/CryingLaughing/StageTourRebinding/releases/download/v1.4.0/StageTourRebinding-1.4.0-MOD-ONLY-Update-win-x64.zip) |
| **FULL** includes Rebinding and BepInEx. Use it only if you have no mod loader. | **MOD-ONLY** is for anyone with [Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs), Rebinding or compatible BepInEx already installed. |

1. Close STAGE TOUR. In Steam, right-click the game and choose **Manage → Browse local files**. Find `StageTour.exe`.
2. Drag the contents of the ZIP into that folder. For **MOD-ONLY**, merge the `BepInEx` folders and replace only matching Rebinding files. Keep your settings and other plugins.
3. Launch through Steam and join with your usual device. The first launch can take a little longer. In **Settings**, select **Controls**, then choose **Control Configuration** to edit bindings or **Instrument Calibration** to set timing.

**Using both mods?** Rebinding and [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs) share one loader. Install FULL once, then use the other mod’s MOD-ONLY ZIP. Each mod keeps its files in its own plugin folder.

**Check an existing loader or install BepInEx separately**

The tested loader is **BepInEx 6.0.0-be.793** for Unity IL2CPP on Windows x64. If you see `BepInEx`, `winhttp.dll`, `doorstop_config.ini` or `dotnet` and are unsure what’s installed, check the [loader setup](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html) before proceeding. Never overwrite an existing loader.

For a separate installation on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), follow the [BepInEx instructions](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html), then add MOD-ONLY. Skip this if you used FULL.

</details>

## Calibrate an instrument

Open **Settings → Controls → Instrument Calibration**. If several devices are listed, choose the one you play. For paired MIDI drums, select the kit even if you use a gamepad for menus. **Rename instrument** lets you give it a familiar name.

- **Calibrate instrument** opens the game’s guided test. Follow the prompts, review the result and choose **Save timing**.
- **Adjust timing manually** lets you change the value in 1 ms steps. You can also choose **Enter a number** and type a value from 0 to 999. Choose **Save timing** and try it in a song.
- **Use player timing** removes the saved timing for that instrument. Its name and bindings stay the same.

**Adjusting timing in Quickplay?** Open **Player’s Settings → Advanced Settings**. If you’ve saved timing for this instrument, the slider shows its name and edits the same value you see in Controls. The game’s guided input test uses that value too. With player timing active, Quickplay edits the player’s setting. Only one input offset applies.

![Quickplay Advanced Settings showing the saved timing for Studio Keys](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Quickplay.jpg)

![Instrument Calibration in Settings](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Calibration.jpg)

The saved timing follows the instrument between players, including guests. If two devices look identical to the game and have different timings, choose **Match now** at the main menu. Select the saved name and press a fret, pad or button on that instrument. **Later** keeps player timing until you match it in **Instrument Calibration**.

## Change your first binding

**1. Check your player.** Highlight **Controls** in Settings to see your device, instrument, active scheme and a preview of your assignments. Open **Control Configuration** to edit them.

![Settings with Controls highlighted, showing the keyboard layout for Player 1](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Controls.jpg)

**2. Copy your layout.** Press one button on the device you want to use or choose **Manually Select**. Under **Change Control Scheme**, choose your usual layout. Select **Edit Control Scheme → Create Copy** and name it. The original stays available.

**3. Move Green Fret from 1 to Z.** On a keyboard, choose **Guitar → Green Fret**, select the existing key, choose **Edit** and press <kbd>Z</kbd>. Choose **Add New Binding** to keep the old key and add a second one. With a mouse, you can click the key on the right directly.

| Copy a preset | Change an input |
| :---: | :---: |
| [![Create Copy highlighted on the read-only keyboard preset](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Create-Copy.jpg)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Create-Copy.jpg) | [![Edit selected for Green Fret on key 1](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Edit-Binding.jpg)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Edit-Binding.jpg) |

![Control Bindings editor with Guitar selected and Green Fret bound to Z in the Encore scheme](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Bindings.jpg)

**4. Try it in Quickplay.** Go **Back** and check that your copy is selected. Press <kbd>Z</kbd> to play Green Fret. If you used **Edit**, <kbd>1</kbd> should no longer play that fret. If you chose **Add New Binding**, both keys should work. After a restart, join with the same device and check the scheme name in **Controls**.

### Choose a default

Highlight an action set to preview its bindings. Select it to edit a control. A **+** marks another input for the same action.

On a copy, choose **Edit Control Scheme → Set as Layout Default** to start new players on that scheme. **Set as Device Default** is available for instruments with a distinct serial number. A player’s saved choice comes first, then the device default, the layout default and the game preset. You can clear either default from the same menu.

![Set as Layout Default and Set as Device Default on a saved control scheme](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Defaults.jpg)

### More ways to play

- **Guitar controllers** · Strum up or down to move between the blue action tiles. Press Green to see the inputs for an action, then choose one to edit or remove. Press Red to go back. If your guitar appears as **Xbox Controller**, try **Change Control Scheme → Stage Tour Guitar** and check all five frets and both strum directions before making your copy.
- **CRKD multi-platform Les Paul Collector’s Edition** · In **PC + Mode 8**, your guitar may appear as **XInput Guitar Hero Guitar**. Choose the **Guitar** preset. If you switch modes, check your layout and timing again.
- **Guitar and Arcade** · Lead and Groove share Guitar controls. Four-lane and five-lane Arcade have separate assignments. Use **Menu** to change navigation.
- **Conflicts** · If a key is already in use, cancel, keep both assignments or swap them when offered. Select an existing key to edit or remove just that input.
- **Local co-op** · Give each player a separate copy for different controls. Players using the same named scheme share its bindings.
- **MIDI drums** · Choose the MIDI drum scheme, make a copy and open **Drums**. Edit the assignment and strike the pad or pedal. The number identifies the note your module sends. If two triggers send the same note on the same port, assign them different notes on the module first.

| Two players, two layouts | Multiple MIDI notes for Red Drum |
| :---: | :---: |
| [![Keyboard and guitar players using different schemes](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Two-players.png)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/Two-players.png) | [![Studio Drums with several MIDI notes assigned to Red Drum](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/MIDI.png)](https://raw.githubusercontent.com/CryingLaughing/StageTourRebinding/main/docs/images/MIDI.png) |

If a device is missing, check **Manually Select**. You can only bind inputs that STAGE TOUR receives.

## Reset, recovery and removal

- **Switch back** by choosing the original layout under **Change Control Scheme**. To reset a copy, select it, choose **Edit Control Scheme → Restore Defaults** and confirm **Reset**. This restores every action in that copy.
- **Find your files** in r2modman under **Settings → Browse profile folder**. For a manual install, open the game folder.
- **Back up your settings** by copying `BepInEx\config\StageTourRebinding` with the game closed. The mod keeps layouts in `Schemes.json` and instrument names and timing in `Instruments.json`. If a file is unreadable, it tries the previous valid `.bak` file.
- **Can’t navigate?** Close the game and rename the configuration folder to `StageTourRebinding.saved`. This preserves your files while you return to the original layouts.
- **STAGE TOUR missing?** Choose **Retry game list update** if r2modman couldn’t load the list.
- **Controls missing?** In **Installed**, enable Rebinding and BepInExPack IL2CPP in the same profile and choose **Start modded**. For a manual install, check for exactly one `BepInEx\plugins\StageTourRebinding\StageTourRebinding.dll` in the game folder. Check that your mod version supports your game build.
- **Uninstall** by switching back to an original scheme and closing the game. Remove Rebinding from the profile in r2modman. For a manual install, remove only `BepInEx\plugins\StageTourRebinding`. Keep the shared loader and your configuration folder.

## Support and licence

[Open a GitHub issue](https://github.com/CryingLaughing/StageTourRebinding/issues) with your game build, mod version, device model and what happened in a song. For a binding issue, include the scheme, action, original input and replacement input. For MIDI drums, include the note number. For a timing issue, include the saved value, connection method and whether you reconnected or changed players.

This unofficial community mod adapts the Settings integration and Fret Pick artwork from [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs). It is free for noncommercial use with attribution to [CryingLaughing](https://github.com/CryingLaughing). Keep the [licence and required notices](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE) with your copy.

[Build from source](https://github.com/CryingLaughing/StageTourRebinding/blob/main/BUILD.md) · [Loader notices](https://github.com/CryingLaughing/StageTourRebinding/tree/main/LoaderNotices) · [Mod and loader sources](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)

## AI disclosure

**AI tools wrote all the original code for this mod.** I didn’t write any code myself.

I wanted each player on the same PC to be able to change their controls without affecting anyone else’s layout. I decided how the mod should work, tested it in-game and gave feedback on what needed changing.
