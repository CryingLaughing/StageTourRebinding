# STAGE TOUR Rebinding

Change your controls in STAGE TOUR, save a layout for each player and fine-tune the timing of each instrument. Includes setup for keyboards, guitars, controllers and MIDI drums on Windows.

[**Rebinding on Thunderstore**](https://thunderstore.io/c/stage-tour/p/CryingLaughing/StageTourRebinding/) · [**Nexus Mods**](https://www.nexusmods.com/stagetour/mods/17) · [GitHub release](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) · [Install with r2modman](#install-with-a-mod-manager) · [Change a binding](#change-a-binding) · [Calibrate an instrument](#calibrate-an-instrument)

## What the mod does

- [**Change a binding**](#change-a-binding) — Copy a preset, add inputs and set up separate player layouts.
- [**Choose a default scheme**](#choose-a-default-scheme) — Set a starting layout for new players.
- [**Set up drums and MIDI**](#drums-and-midi) — Assign pads and pedals by playing them.
- [**Calibrate an instrument**](#calibrate-an-instrument) — Save its timing for anyone who plays it.
- [**Adjust timing in Quickplay**](#fine-tune-in-quickplay) — Check whether the slider applies to a player or an instrument.
- [**Match identical devices**](#matching-instruments) — Name each instrument and pair it with the correct timing.
- [**Restore a layout**](#troubleshooting) — Switch back to a preset or reset a copy.

![Green Fret assigned to Z in Control Configuration](images/Bindings.jpg)

*In the Encore layout, Z plays Green Fret. Highlight Guitar to preview the frets and strum bar. A **+** marks another input for the same action.*

## Install on Windows

**Rebinding 1.4.0** supports STAGE TOUR on Steam for Windows x64, builds **27382270** and **27266962**.

A red warning above the main menu names any mod that hasn’t been tested on your game version. Custom Songs and Rebinding share one warning when both are untested. The mods still try to load. If something stops working after a game update, check for a mod update.

### Install with a mod manager

Use **r2modman** to install and update Rebinding without copying files into the game folder. Already installed mods by hand? [Use the manual instructions](#manual-install-from-github-or-nexus-mods) to avoid loading a second copy.

1. Close STAGE TOUR. On [r2modman by ebkr](https://thunderstore.io/package/ebkr/r2modman/), choose **Download**. Open the ZIP and run **r2modman Setup**. The **Risk of Rain 2** page hosts the manager for all supported games.
2. Open r2modman and let the game list load. Search for **STAGE TOUR** and choose **Select game**. If asked, choose **Steam → Select platform**.
3. Choose **Default → Select** or open your usual profile. A profile is the set of mods you play with.
4. Open **Online** and search for **StageTourRebinding** by **CryingLaughing**. Choose **Download**, leave the latest version selected and click **Download with dependencies**. r2modman installs the required BepInEx loader for you.
5. Choose **Start modded** in r2modman each time you play. Join with your device and open **Settings → Controls** in the game.

**To update**, close the game and open the same profile. Under **Installed**, expand **StageTourRebinding**. If **Update** appears, choose it, then **Download with dependencies**. Use **Update all** only if you want to update every mod in that profile.

**Want both mods?** Install [Custom Songs](https://thunderstore.io/c/stage-tour/p/CryingLaughing/StageTourCustomSongs/) in the same profile. They share one loader.

**STAGE TOUR missing?** Choose **Retry game list update** if r2modman couldn’t load the list.

![Control Configuration and Instrument Calibration in Settings](images/Controls.jpg)

*Highlight Controls to check your player, instrument and current scheme before opening the editor. Select **Control Configuration** to edit bindings or **Instrument Calibration** to adjust timing.*

<a id="manual-install-from-github"></a>

### Manual install from GitHub or Nexus Mods

If you installed with r2modman, [skip to changing a binding](#change-a-binding). Your saved layouts, instrument names and timings stay in place when you update.

Choose **one ZIP** based on what’s already in your game folder.

- **MOD-ONLY – Update** if you already have Rebinding, Custom Songs or BepInEx 6.0.0-be.793 for Unity IL2CPP. Use this even when you’re adding Rebinding to Custom Songs for the first time.
- **FULL – First Install** if the game has no mods or loader. It includes BepInEx. Rebinding and Custom Songs share one loader, so you only need FULL once.

**Before downloading FULL**, read the [first-install terms](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.4.0/docs/FirstInstall.txt). You must **read and agree to both Microsoft licences** for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.4.0/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.4.0/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

On [Nexus Mods](https://www.nexusmods.com/stagetour/mods/17?tab=files), the main **Manual** button downloads **FULL**. If you already have BepInEx, open **Files** and choose **MOD-ONLY**. The [GitHub release](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) has the same two ZIPs.

1. Close STAGE TOUR. In your Steam Library, right-click the game and choose **Manage → Browse local files**.
1. Open the ZIP and drag its contents into the folder containing `StageTour.exe`. For MOD-ONLY, merge the **BepInEx** folders and replace only matching Rebinding files. Leave other plugins and settings in place.
1. Launch the game through Steam. The first launch can take a little longer. Join with your device and open **Settings → Controls**.

**Unsure which loader you have?** If you see BepInEx, winhttp.dll, doorstop_config.ini or a dotnet folder, check the [installation instructions](https://github.com/CryingLaughing/StageTourRebinding#install-on-windows) first. Never overwrite an existing loader.

For a separate loader install on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), then add MOD-ONLY. Skip this if you used FULL.

## Change a binding

Open **Settings → Controls → Control Configuration**. Press a fret, pad, key or button once to select your device. You can also choose **Manually Select** and pick it from the list.

**Guitar listed as Xbox Controller?** Try **Change Control Scheme → Stage Tour Guitar**. Check all five frets and both strum directions before copying the layout.

On a CRKD multi-platform Les Paul Collector’s Edition, **PC + Mode 8** can appear as **XInput Guitar Hero Guitar**. Choose the **Guitar** preset. If you switch modes, check your layout and timing again. A layout saved in gamepad mode may only appear in that mode.

![Selecting a DualSense controller](images/DualSense.png)

*Highlight a device to preview it before you confirm. The picture shows a DualSense.*

1. Open **Change Control Scheme** and select your usual layout.
1. Choose **Edit Control Scheme → Create Copy**. Give the copy a name you’ll recognise.
1. Highlight an action set to preview it. You can hover, scroll over the action sets or use your usual menu controls. Select the action set to enter the list.
1. Choose the action you want to change. To play Green Fret with Z on a keyboard, open **Guitar → Green Fret**, select the current key, choose **Edit** and press **Z**.
1. Go **Back** and check that your copy is selected in Controls. Try the new binding in Quickplay.

| Copy a preset | Change an input |
| :---: | :---: |
| [![Create Copy highlighted on the read-only keyboard preset](images/Create-Copy.jpg)](images/Create-Copy.jpg) | [![Edit selected for Green Fret on key 1](images/Edit-Binding.jpg)](images/Edit-Binding.jpg) |

**Using a guitar?** Strum up or down to move between the blue action tiles. Press Green to see the inputs for that action. Choose one to **Edit** or **Remove**. Press Red to go back. With a mouse, click an input on the right.

**Seeing Green Fret and Solo Green Fret?** On build **27382270**, the default Guitar layout lists both. To change just one, select that input on your copy and choose **Edit**. Your guitar needs to report separate solo fret inputs to use them.

**Want two inputs for one action?** Choose **Add New Binding** to keep the existing input and add another. If the new input is already in use, you can cancel, keep both assignments or swap them when available.

**Lead and Groove** share the Guitar layout. **4-Lane Arcade** and **5-Lane Arcade** have separate controls. Use **Menu** to change how you navigate.

**Playing together?** Make a separate copy for each player who wants different controls. Anyone using the same named copy shares its bindings.

![Two local players with separate control schemes](images/Two-players.png)

*Studio Keys and Guitar 1 are instrument names. Check the control scheme on the right to see which layout each player is using.*

### Choose a default scheme

Select a copy under **Change Control Scheme**, then open **Edit Control Scheme**. Here you can rename, copy, reset or delete it.

![Set as Layout Default and Set as Device Default on a saved control scheme](images/Defaults.jpg)

- **Set as Layout Default** gives new players a starting scheme for devices with the same input layout. For example, use this to give everyone who joins on a keyboard your preferred keys.
- **Set as Device Default** applies to one instrument. This option appears when the instrument reports a distinct serial number. If two identical devices share an identifier, use separate player schemes.
- **Clear Layout Default** or **Clear Device Default** removes that preference and keeps the copy.

A player’s own saved choice comes first, followed by the device default, the layout default and finally the game preset. Renaming a copy keeps its defaults. Deleting the copy clears them. Go **Back** to save.

## Drums and MIDI

In **Control Configuration**, select your kit. For a MIDI kit, choose the MIDI drum scheme under **Change Control Scheme**, then select **Edit Control Scheme → Create Copy**.

Open **Drums** and choose the drum or cymbal you want to play. Select an existing input and choose **Edit**, or choose **Add New Binding** to keep the existing inputs. When the game starts listening, strike the pad or press the pedal.

![Multiple MIDI notes assigned to Red Drum](images/MIDI.png)

*Several MIDI notes can play Red Drum. Edit just the note you want to change, or add a second pad to the same drum.*

**Why does my snare say Bongo (60)?** The number is the MIDI note your kit sends. The name comes from the [General MIDI](https://www.cs.cmu.edu/~music/cmp/archives/cmsip/readings/GMSpecs_PercMap.htm) drum chart. If hitting your snare sends note 60, you can still assign it to Red Drum.

**Two pads trigger the same drum?** If they send the same note on the same MIDI port, give them different note numbers on your drum module first. Then bind each pad separately.

## Calibrate an instrument

Join with the instrument you want to use, then open **Settings → Controls → Instrument Calibration**. If several devices are listed, choose the one you play. For a MIDI kit paired to a gamepad, choose the kit.

![Instrument Calibration in the Controls tab](images/Calibration.jpg)

- **Calibrate instrument** opens the game’s guided test. Follow the prompts and review the result when you return to Controls.
- **Adjust timing manually** lets you change the value in 1 ms steps. If you already know your timing, choose **Enter a number** and type a whole number from 0 to 999.

Choose **Save timing** and try a familiar song in Quickplay. Anyone who plays that instrument uses the saved value, including guests. This applies to Guitar, Arcade and Drums. Audio, video and microphone calibration stay separate.

### Fine-tune in Quickplay

Between songs, open **Player’s Settings → Advanced Settings**. Check the label beside the slider before you adjust it.

- **An instrument name** means you’re changing the timing for everyone who uses that instrument. Controls and Quickplay share this value and remember it after you restart.
- **Timing · Player** means the change applies only to your player.

![Quickplay timing for the keyboard named Studio Keys](images/Quickplay.jpg)

*Studio Keys is the name of the keyboard. Moving this slider changes its timing for anyone who plays it.*

If you use the game’s input calibration test, accepting the result updates whichever timing is active. If you start the test from **Instrument Calibration**, review the result and choose **Save timing** to apply it.

### Matching instruments

If you have two identical guitars, use **Rename instrument** to give each one a name you’ll recognise. If the game can’t tell them apart and they have different timings, choose **Match now** at the main menu. Select a saved name and press a fret on the matching guitar. For drums or a controller, hit a pad or press a button.

You may need to match them again after reconnecting. Choose **Later** to use player timing until you match the device in **Instrument Calibration**. If the saved timings are identical, the game applies that value automatically.

![Match identical devices at the main menu](images/Match.jpg)

Some drivers list wired and wireless connections as separate devices. If a new device appears when you switch connections, calibrate it once on that connection.

**Prefer each player’s own timing?** Choose **Use player timing** and confirm. This clears the timing saved for the instrument and keeps its name and bindings. Saving **0 ms** gives everyone using that instrument a fixed value of zero.

## Troubleshooting

**Controls missing?** If Steam just updated, check whether the [latest release](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) supports your game build. In r2modman, check that Rebinding and BepInExPack IL2CPP are enabled under **Installed** in the same profile. Choose **Start modded**. For a manual install, look for `BepInEx\plugins\StageTourRebinding\StageTourRebinding.dll` in the game folder. Make sure you haven’t put one BepInEx folder inside another.

**Where are my saved layouts?** In r2modman choose **Settings → Browse profile folder**. For a manual install, open the game folder. Your files are in `BepInEx\config\StageTourRebinding`.

**Device missing?** For bindings, check **Manually Select**. For timing, join with the device first. The editor can only bind inputs the game receives.

**Want your original controls back?** Choose the original layout under **Change Control Scheme** to switch back without losing your copy. To reset the copy itself, select it, choose **Edit Control Scheme → Restore Defaults** and confirm **Reset**. This resets every action in that copy.

**Can’t navigate the menu?** Close the game and rename `BepInEx\config\StageTourRebinding` to `StageTourRebinding.saved`. This keeps your files while you try the original controls again.

**Moving to another PC?** Close STAGE TOUR and copy `BepInEx\config\StageTourRebinding`. Your bindings are in `Schemes.json`. Your instrument names and timing are in `Instruments.json`.

**Removing Rebinding?** Switch to an original layout and close the game. In r2modman, uninstall Rebinding under **Installed**. For a manual install, remove `BepInEx\plugins\StageTourRebinding`. Keep the shared loader for Custom Songs and other mods. Keep your configuration folder if you want your layouts and instrument timings later.

**Still having trouble?** [Report the issue on GitHub](https://github.com/CryingLaughing/StageTourRebinding/issues). Include your game build, mod version, device model, the steps you took and what happened. For a timing issue, include the saved value and whether you switched players or reconnected the device.

This unofficial mod adapts the Settings integration and Fret Pick artwork from [STAGE TOUR Custom Songs](https://github.com/CryingLaughing/StageTourCustomSongs). I’m sharing it for noncommercial use under the [project’s licence](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE), with attribution to CryingLaughing.

**AI disclosure**

AI tools wrote all the original code for STAGE TOUR Rebinding. My role was to direct the design and testing.
