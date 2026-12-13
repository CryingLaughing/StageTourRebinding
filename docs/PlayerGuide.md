# STAGE TOUR Rebinding

I wanted to change my controls without leaving STAGE TOUR. Here’s how to install the mod on Windows, copy your layout and rebind a keyboard, controller, guitar or drum kit in Settings.

## What the mod does
I’ve brought back STAGE TOUR’s own **Control Configuration** screen. You can move your frets to Z X C V B, put Stage Power on a button or change which pad hits the red drum. Make a copy of your usual layout first so you can always switch back.

[**Download the mod on GitHub**](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)  •  [Jump to the first binding](#change-a-binding)

![the guitar bindings](images/Bindings.jpg)

*I called my copy Encore and moved Green Fret from 1 to Z. The blue tab shows which controls I’m editing. The white outline shows what I’ve selected.*

## Install on Windows
Rebinding 1.1.0 is for STAGE TOUR on Steam, Windows x64, build 27266962. Open [**the latest release on GitHub**](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) and choose **one ZIP**.

- **MOD-ONLY – Update** if you already have Rebinding, Custom Songs or BepInEx 6.0.0-be.793 for Unity IL2CPP. Use this one even if it’s your first time adding Rebinding to Custom Songs.
- **FULL – First Install** if this is your first mod and you have no loader. It includes BepInEx. You only need FULL once across both mods.

**Before downloading FULL**, read the [first-install terms](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.1.0/docs/FirstInstall.txt). You must **read and agree to both Microsoft licences** for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.1.0/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.1.0/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

1. Close STAGE TOUR. In your Steam Library, right-click the game and choose **Manage → Browse local files**.
1. Drag the contents of your ZIP into the folder containing `StageTour.exe`. For MOD-ONLY, merge the **BepInEx** folders and replace only matching Rebinding files. Keep your other plugins and settings.
1. Launch through Steam. The first launch can take a little longer. Join with your device and open **Settings → Controls → Control Configuration**.

![the Controls tab](images/Controls.jpg)

*Highlight Controls to check your player, instrument and current scheme before opening the editor.*

**Unsure which loader you have?** If you see BepInEx, winhttp.dll, doorstop_config.ini or a dotnet folder, check the [installation instructions](https://github.com/CryingLaughing/StageTourRebinding#install-on-windows) first. Never overwrite an existing loader.

For a separate loader install on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), then add MOD-ONLY. Skip this if you used FULL.

## Change a binding
Press a button on the device you want to change, or choose **Manually Select** and pick it from the list.

![the device picker](images/DualSense.png)

*The picture changes as you move through the list. Here I’ve highlighted a DualSense.*

1. Open **Change Control Scheme** and pick the layout you usually play with. Choose **Edit Control Scheme → Create Copy** and give the copy a name.
1. For the keyboard example above, open **Guitar**. Highlight the key to the right of **Green Fret**, choose **Edit** and press **Z**. Repeat for the other frets and strums.
1. Go **Back**, check your scheme name in Settings and try it in Quickplay.

**Want two keys for one action?** Select the action on the left to add an input. Select a key on the right to change or remove just that key. If the key is already in use, you can cancel, keep both assignments or swap them when available.

**Lead and Groove** share the Guitar layout. **4-Lane Arcade** and **5-Lane Arcade** have separate controls. Use **Menu** to change how you navigate.

**Playing together?** Make a separate copy for each player who wants different controls. Anyone using the same named copy shares its bindings.

![two local players](images/Two-players.png)

*Player 1 is using Encore on keyboard. Player 2 still has the default gamepad layout.*

**Updating from 1.0?** Look under **Change Control Scheme** for **Imported** or **Layout 1–3**. Select the copy you want and go Back. Your original files stay in place.

## Drums and MIDI
Pick the device your kit uses in STAGE TOUR. For MIDI, choose the MIDI drum scheme and make a copy. Open **Drums**, select the assignment beside the drum or cymbal and choose **Edit**. Hit the pad or press the pedal when the game starts listening.

![MIDI assignments](images/MIDI.png)

*Several notes can play Red Drum. In this example I replaced note 38 with 60 and kept the other assignments.*

**What do the numbers mean?** Each number is a signal from your drum module. The name beside it is a [General MIDI](https://www.cs.cmu.edu/~music/cmp/archives/cmsip/readings/GMSpecs_PercMap.htm) hint. If you hit your snare and see **Bongo (60)**, your snare is sending note 60. You can still bind it to Red Drum.

If two pads send the same note on the same port, the game can’t tell them apart. Give them different notes on the module first. I tested MIDI with simulated inputs in Quickplay. Your kit needs to send signals STAGE TOUR can see.

## Found a bug?
**Controls missing?** Check for `BepInEx\plugins\StageTourRebinding\StageTourRebinding.dll` in the game folder. Make sure you haven’t put one BepInEx folder inside another.

**Device missing?** Check **Manually Select**. The editor can only bind inputs the game receives.

**Want your old controls back?** Pick the original layout under **Change Control Scheme**. To reset a copy, select it and open **Change Control Scheme** again. Choose **Reset current scheme** to restore every action in that copy.

**Can’t navigate the menu?** Close the game and rename `BepInEx\config\StageTourRebinding` to `StageTourRebinding.saved`. This keeps your files while you try the original controls again.

**Removing Rebinding?** Switch to an original layout, close the game and remove `BepInEx\plugins\StageTourRebinding`. Keep the shared loader for Custom Songs and other mods. Keep your configuration folder if you want your layouts later.

If you hit a bug, [open an issue on GitHub](https://github.com/CryingLaughing/StageTourRebinding/issues). Tell me the game build, mod version, device, scheme, action you changed and what happened in a song.

I’m sharing this community mod for noncommercial use under the [project’s licence](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE), with attribution to CryingLaughing.

**Development disclosure**

I used AI tools extensively to develop STAGE TOUR Rebinding.
