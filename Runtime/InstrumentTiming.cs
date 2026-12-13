using System;
using HarmonyLib;
using RebirthClient.Common;
using RebirthClient.Common.Players;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Parsing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TourKeys;

internal static class InstrumentTiming
{
    internal static void Install(Harmony harmony)
    {
        // Each playable lane controller creates its own engine. Leave vocals,
        // microphone calibration and the shared song clock entirely native.
        foreach (var type in new[] { typeof(FiveFretController), typeof(PadController), typeof(FourLaneDrumsController) })
        {
            try
            {
                var initialize = AccessTools.DeclaredMethod(type, nameof(PlayerController.Initialize))
                    ?? throw new MissingMethodException(type.FullName, nameof(PlayerController.Initialize));
                harmony.Patch(initialize, postfix: new HarmonyMethod(typeof(InstrumentTiming), nameof(Apply)));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Rebinding: instrument timing unavailable for " + type.Name + ". " + e.Message);
            }
        }
    }

    // Resolve ownership afresh on every song. Slots, guest profiles and paired
    // devices can all change independently between visits to the editor.
    internal static InputDevice Device(Player player, bool drums)
    {
        var local = player?.TryCast<LocalPlayer>();
        if (local?.Profile == null || local.Profile.IsBot) return null;
        var players = GlobalVariables.Players?._players;
        var input = GlobalVariables.Input;
        int count = Math.Min(players?.Length ?? 0, input?._playerInputs?.Length ?? 0);
        for (int i = 0; i < count; ++i)
        {
            if (players[i]?.Pointer != local.Pointer) continue;
            // A MIDI pairing has its own timing. Do not reuse the menu
            // controller's offset if the kit is disconnected or unconfigured.
            InputDevice device = drums && input.HasMidiPairing(i)
                ? input.GetPlayerMidiDevice(i) : input.GetPlayerMainDevice(i);
            // Unity can suspend an assigned keyboard while the game is in
            // the background. A suspended input still owns this song's lane.
            return device is { added: true } ? device : null;
        }
        return null;
    }

    private static void Apply(HighwayController __instance, bool __3)
    {
        // Initialize(manager, player, chart, isReplay, trackerInputs)
        if (__3 || !__instance) return;
        try
        {
            var device = Device(__instance.Player, __instance.TryCast<FourLaneDrumsController>() != null);
            if (device == null || InstrumentStore.Offset(device) is not int ms) return;
            var config = __instance.EngineControl?.GetConfig();
            if (config == null || config.IsReplay || config.IsBot || config.IsRemotePlayer) return;

            // Set the absolute offset on this song's live engine before its
            // first tick. The slider shows this same value. The native profile
            // and raw input timestamps stay intact, including for a saved zero.
            var offset = Microseconds.FromMilliseconds(ms);
            config._InputOffset_k__BackingField = offset;
            var highway = __instance.Highway;
            if (highway) highway.InputOffsetSetting = offset.ToSeconds();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Rebinding: could not apply instrument timing. " + e.Message);
        }
    }
}
