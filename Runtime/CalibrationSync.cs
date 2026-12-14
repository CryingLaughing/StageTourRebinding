using System;
using HarmonyLib;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.PlayerPanels;
using RebirthClient.Common.Menu.Settings;
using RebirthClient.Common.Players;
using RebirthClient.Menu.Calibration;
using RebirthCommon.Info;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TourKeys;

// Player timing lives in the original profile. An instrument override lives
// only in Instruments.json. Route both views to the same active value.
internal static class CalibrationSync
{
    [ThreadStatic] internal static bool Native;
    static readonly AdvancedSettingsPanelMenu[] panels = new AdvancedSettingsPanelMenu[4];
    static bool refresh;
    static string warning;

    internal static void Install(Harmony h)
    {
        void Before(string method, string handler) =>
            h.Patch(AccessTools.DeclaredMethod(typeof(PlayerExtensions), method),
                prefix: new HarmonyMethod(typeof(CalibrationSync), handler));
        Before(nameof(PlayerExtensions.GetInputCalibrationMilliseconds), nameof(ReadMs));
        Before(nameof(PlayerExtensions.GetInputCalibration), nameof(ReadSeconds));
        Before(nameof(PlayerExtensions.SetInputCalibrationMilliseconds), nameof(WriteMs));
        Before(nameof(PlayerExtensions.SetInputCalibration), nameof(WriteSeconds));

        foreach (string method in new[] { "OnInitialize", "OnRefresh" })
            h.Patch(AccessTools.DeclaredMethod(typeof(AdvancedSettingsPanelMenu), method),
                postfix: new HarmonyMethod(typeof(CalibrationSync), nameof(PanelOpened)));
        // IL2CPP can inline the native setter inside the slider callback.
        h.Patch(AccessTools.DeclaredMethod(typeof(AdvancedSettingsPanelMenu), "_OnInitialize_b__3_2"),
            prefix: new HarmonyMethod(typeof(CalibrationSync), nameof(Adjust)));
    }

    internal static int PlayerTiming(Player player)
    {
        bool prior = Native;
        Native = true;
        try { return PlayerExtensions.GetInputCalibrationMilliseconds(player); }
        finally { Native = prior; }
    }

    static InputDevice Active(Player player)
    {
        if (Native || player == null) return null;
        try
        {
            var instrument = player.Profile?.Instrument;
            if (instrument is null or Instrument.Vocals or Instrument.Harmony) return null;
            return InstrumentTiming.Device(player, instrument is Instrument.FourLaneDrums or Instrument.ProDrums);
        }
        catch (Exception) { return null; } // player leaving or still being registered
    }

    static bool ReadMs(Player __0, ref int __result)
    {
        if (InstrumentStore.Offset(Active(__0)) is not int value) return true;
        __result = value;
        return false;
    }

    static bool ReadSeconds(Player __0, ref double __result)
    {
        if (InstrumentStore.Offset(Active(__0)) is not int value) return true;
        __result = value / 1000d;
        return false;
    }

    static bool WriteMs(Player __0, int __1) => Route(Active(__0), __1);
    static bool WriteSeconds(Player __0, double __1) => Route(Active(__0), __1 * 1000d);

    // The calibration wizard can explicitly select a kit or its menu
    // controller regardless of the part currently selected in Quickplay.
    internal static bool StoreWizard(InputDeviceCalibrationAdjust test)
    {
        var player = test._inputTestingPlayer;
        var kind = test._deviceType;
        if (kind is not (DeviceTypeForCalibration.Primary or DeviceTypeForCalibration.Midi)) return true;
        var device = InstrumentTiming.Device(player, kind == DeviceTypeForCalibration.Midi);
        if (kind == DeviceTypeForCalibration.Midi && device?.TryCast<Minis.MidiDevice>() == null) return true;
        return Route(device, test._lastLatencyResult.ToSeconds() * 1000d);
    }

    // Returning true delegates the write to Stage Tour. Once a saved device
    // owns the setting, even a failed write must never change the fallback.
    static bool Route(InputDevice device, double milliseconds)
    {
        if (InstrumentStore.Offset(device) is not int old) return true;
        Changed();
        if (!double.IsFinite(milliseconds) || milliseconds < -0.0001 || milliseconds > 999.0001)
        {
            warning = "Timing was not saved. Choose a value from 0 to 999 ms.";
            return false;
        }
        int value = (int)Math.Round(milliseconds, MidpointRounding.AwayFromZero);
        if (old == value) return false;
        try
        {
            if (InstrumentStore.Candidates(device).Length != 0)
            {
                warning = "Choose the instrument’s name in Settings → Controls → Instrument Calibration before changing its shared timing.";
                return false;
            }
            InstrumentStore.SetOffset(device, value);
        }
        catch (Exception e)
        {
            warning = "Could not save the new timing. Check the Rebinding configuration folder. The previous timing is still active.";
            Debug.LogWarning("Rebinding: failed to save instrument timing. " + e.Message);
        }
        return false;
    }

    internal static void Changed() => refresh = true;

    static bool Adjust(AdvancedSettingsPanelMenu __instance, int __0)
    {
        Changed();
        return Route(Active(__instance.Player), __0);
    }

    static void PanelOpened(AdvancedSettingsPanelMenu __instance)
    {
        if (!__instance || __instance.Player == null) return;
        int index = __instance.PlayerIndex;
        if ((uint)index >= panels.Length) return;
        panels[index] = __instance;
        Changed();
        // The panel can open after our Update, just before the first draw.
        // Supply the label now, but let the slider finish initializing.
        try { UpdatePanel(__instance, labelOnly: true); }
        catch (Exception e) { Debug.LogWarning("Rebinding: could not initialize timing label. " + e.Message); }
    }

    static void UpdatePanel(AdvancedSettingsPanelMenu panel, bool labelOnly = false)
    {
        var slider = panel._inputCalibrationSlider;
        if (!slider || panel.Player == null) return;
        var device = Active(panel.Player);
        int? offset = InstrumentStore.Offset(device);
        if (!labelOnly)
        {
            int ms = offset ?? PlayerTiming(panel.Player);
            if (slider.Value != ms) slider.SetValueWithoutNotify(ms);
        }

        var label = slider.GetComponent<SettingFieldLocalizer>()?._nameText;
        if (!label)
            foreach (var text in slider.GetComponentsInChildren<TMP_Text>(true))
                if (text.Pointer != slider._valueText?.Pointer) { label = text; break; }
        if (!label) return;
        string name = offset.HasValue ? InstrumentStore.Name(device) : "Player";
        TimingLabel.Show(panel.PlayerIndex, label, slider, name);
    }

    internal static void Tick()
    {
        TimingLabel.Tick();
        if (!refresh) return;
        refresh = false;
        try
        {
            for (int i = 0; i < panels.Length; i++)
            {
                var panel = panels[i];
                if (!panel || !panel.isActiveAndEnabled) { panels[i] = null; continue; }
                UpdatePanel(panel);
            }
            SettingsEntry.UpdatePlayers();
            if (warning == null) return;
            string message = warning;
            warning = null;
            SettingsEntry.TimingWarning(message);
        }
        catch (Exception e) { Debug.LogWarning("Rebinding: could not refresh timing. " + e.Message); }
    }
}
