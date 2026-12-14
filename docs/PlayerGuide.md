# STAGE TOUR Rebinding

I wanted to change my controls without leaving STAGE TOUR. Here’s how to install Rebinding 1.3.2 on Windows, set the timing for each instrument and change your bindings in Settings.

## What the mod does
I’ve brought back STAGE TOUR’s own **Control Configuration** screen. You can move your frets to Z X C V B, put Stage Power on a button or change which pad hits the red drum. **Instrument Calibration** lets you share the same guitar with a guest and keep its timing when you switch players.

[**Download the mod on GitHub**](https://github.com/CryingLaughing/StageTourRebinding/releases/latest)  •  [Calibrate an instrument](#calibrate-an-instrument)  •  [Jump to the first binding](#change-a-binding)

![the guitar bindings](images/Bindings.jpg)

*I called my copy Encore and moved Green Fret from 1 to Z. The blue tab shows which controls I’m editing. The white outline shows what I’ve selected.*

## Install on Windows
This guide covers STAGE TOUR on Steam (Windows x64, build 27266962). Open [**the latest release on GitHub**](https://github.com/CryingLaughing/StageTourRebinding/releases/latest) and choose **one ZIP**.

- **MOD-ONLY – Update** if you already have Rebinding, Custom Songs or BepInEx 6.0.0-be.793 for Unity IL2CPP. Use this one even if it’s your first time adding Rebinding to Custom Songs.
- **FULL – First Install** if this is your first mod and you have no loader. It includes BepInEx. You only need FULL once across both mods.

**Before downloading FULL**, read the [first-install terms](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.3.2/docs/FirstInstall.txt). You must **read and agree to both Microsoft licences** for the [.NET runtime](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.3.2/LoaderNotices/dotnet-runtime-Windows-LICENSE-MSFT.txt) and [DiaSymReader Native](https://github.com/CryingLaughing/StageTourRebinding/blob/v1.3.2/LoaderNotices/Microsoft.DiaSymReader.Native-LICENSE.txt). If you do not agree to both, do not download, use or redistribute FULL.

1. Close STAGE TOUR. In your Steam Library, right-click the game and choose **Manage → Browse local files**.
1. Drag the contents of your ZIP into the folder containing `StageTour.exe`. For MOD-ONLY, merge the **BepInEx** folders and replace only matching Rebinding files. Keep your other plugins and settings.
1. Launch through Steam. The first launch can take a little longer. Join with your device, open **Settings** and select **Controls**. Choose **Control Configuration** for bindings or **Instrument Calibration** for timing.

![the Controls tab](images/Controls.jpg)

*Highlight Controls to check your player, instrument and current scheme. Click either option, or confirm the tab to move focus to Control Configuration and move down for Instrument Calibration.*

**Unsure which loader you have?** If you see BepInEx, winhttp.dll, doorstop_config.ini or a dotnet folder, check the [installation instructions](https://github.com/CryingLaughing/StageTourRebinding#install-on-windows) first. Never overwrite an existing loader.

For a separate loader install on a clean game, use the [official BepInEx #793 Windows x64 IL2CPP ZIP](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), then add MOD-ONLY. Skip this if you used FULL.

## Calibrate an instrument
You can do this with your usual layout. Open **Settings → Controls → Instrument Calibration**. If you see a list, choose the device you’ll play. For a MIDI kit paired to a gamepad, choose the kit. Use **Rename instrument** to give it a name you’ll recognise later.

![Instrument Calibration in the Controls tab](images/Calibration.jpg)

- **For a guided test**, choose **Calibrate instrument** and follow the game’s prompts. Review the result when you return to Controls.
- **If you know the timing**, choose **Adjust timing manually**. Use **Increase by 1 ms** or **Decrease by 1 ms**, or choose **Enter a number** and type a whole number from 0 to 999.

Choose **Save timing** and try a song in Quickplay. Anyone playing that instrument uses the saved value, including guests.

### Fine-tune the same timing in Quickplay

Open **Player’s Settings → Advanced Settings**. Check the timing label before you move the slider. Long instrument names scroll back and forth so you can read the whole name. The arrows and number stay in place.

- **An instrument name** means the slider changes that instrument for everyone who plays it. If you saved 37 ms for Studio Keys in Controls and change it to 42 ms here, Controls will show 42 ms when you return.
- **Player** means the slider changes your own setting. Choose **Use player timing** in Controls to return to this mode. The original player value is still there.

![The Quickplay slider shows Studio Keys at 42 ms](images/Quickplay.jpg)

The game’s input calibration test follows the same rule when you accept a result. If you start the test from **Instrument Calibration**, review the result and choose **Save timing** to apply it. Audio, video and microphone settings are independent.

### Matching instruments

**Two identical guitars?** If the game can’t tell them apart and their timings differ, choose **Match now** at the main menu. Select the saved name and press a fret on that guitar. For a kit or controller, strike a pad or press a button. You may need to match them again after reconnecting. **Later** keeps each player’s timing until you open **Instrument Calibration** and match the device.

![The main menu offers Match now or Later when timings differ](images/Match.jpg)

When both instruments have the same saved timing, it applies automatically. A name helps you recognise an instrument, but the game still needs a way to identify it. Some drivers report wired and wireless use separately. Others show the same device for both connections. If switching connections gives you a new device in the list, calibrate it once on that connection.

**Want the player’s timing back?** Choose **Use player timing** and confirm. Saving 0 ms sets a fixed value of zero. Removing the saved timing lets the game use each player’s original value again. Your bindings, instrument name, microphone and audio/video settings stay the same.

## Change a binding
Open **Settings → Controls → Control Configuration**. Press one fret, pad, key or button on the device you want to change. You can also choose **Manually Select** and pick it from the list.

**Guitar showing up as Xbox Controller?** Some guitars use the same Windows input system as an Xbox pad. Try **Change Control Scheme → Stage Tour Guitar**. Check that all five frets and both strum directions have assignments before copying the layout. The **Menu** and **Guitar** controls are separate.

On the CRKD multi-platform Les Paul Collector’s Edition we checked, **PC + Mode 8** appeared as **XInput Guitar Hero Guitar** with the **Guitar** preset. If you switch modes, check your control scheme and timing again. A custom layout saved in gamepad mode may be listed only in that mode.

![the device picker](images/DualSense.png)

*The picture changes as you move through the list. Here I’ve highlighted a DualSense.*

1. Open **Change Control Scheme** and pick the layout you usually play with. Choose **Edit Control Scheme → Create Copy** and give the copy a name.
1. For the keyboard example above, open **Guitar → Green Fret**. Select the current key, choose **Edit** and press **Z**. Repeat for the other frets and strums.
1. Go **Back**, check your scheme name in Settings and try it in Quickplay.

**Using a guitar?** Strum up or down to move through the blue actions. Press Green to open an action, then select an input to edit or remove it. Press Red to go back. With a mouse, you can click an input on the right directly.

**Want two keys for one action?** Open the action and choose **Add New Binding**. If the key is already in use, you can cancel, keep both assignments or swap them when available.

**Lead and Groove** share the Guitar layout. **4-Lane Arcade** and **5-Lane Arcade** have separate controls. Use **Menu** to change how you navigate.

**Playing together?** Make a separate copy for each player who wants different controls. Anyone using the same named copy shares its bindings.

![two local players](images/Two-players.png)

*Player 1 renamed the keyboard Studio Keys. Player 2 is using Guitar 1. Each player’s control scheme is shown on the right.*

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

**Removing Rebinding?** Switch to an original layout, close the game and remove `BepInEx\plugins\StageTourRebinding`. Keep the shared loader for Custom Songs and other mods. Keep your configuration folder if you want your layouts and instrument timings later.

If you hit a bug, [open an issue on GitHub](https://github.com/CryingLaughing/StageTourRebinding/issues). Tell me the game build, mod version, device, scheme, action you changed and what happened in a song.

I’m sharing this community mod for noncommercial use under the [project’s licence](https://github.com/CryingLaughing/StageTourRebinding/blob/main/LICENSE), with attribution to CryingLaughing.

**Development disclosure**

I used AI tools extensively to develop STAGE TOUR Rebinding.
