using System;
using System.Collections.Generic;
using System.Linq;
using RebirthClient.Common.Input.Actions;
using UnityEngine.InputSystem;
using Manager = RebirthClient.Common.Input.InputManager;
using Schemes = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.InputSystem.InputControlScheme>;
using Bindings = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.InputSystem.InputBinding>;

namespace TourKeys;

// The stock page edits DefaultActions. Each joined player has separate action
// objects with callbacks already attached, so replace only their binding data.
internal static class PlayerSync
{
    sealed class Target
    {
        readonly PlayerActions actions;
        readonly Manager.PlayerInputs player;
        readonly Schemes before, after;
        readonly string previous, group;
        readonly List<(InputActionMap map, Bindings before, Bindings after)> maps = new();
        readonly List<(InputAction action, bool enabled)> states = new();

        internal Target(InputActionAsset source, PlayerActions target, Manager.PlayerInputs owner, string selected)
        {
            actions = target;
            player = owner;
            previous = selected;
            before = target.Asset.m_ControlSchemes;
            after = new Schemes(source.m_ControlSchemes.ToArray());
            if (!string.IsNullOrEmpty(previous))
                group = before.FirstOrDefault(s => s.name == previous || s.bindingGroup == previous)?.bindingGroup;

            foreach (var map in target.Asset.m_ActionMaps)
            {
                var original = source.FindActionMap(map.name, true);
                var rows = original.m_Bindings;
                // Copy the native value-type arrays. Later edits on the page
                // must not reach a player until the next successful close.
                maps.Add((map, map.m_Bindings, rows == null ? null : new Bindings(rows.ToArray())));
                foreach (var action in map.m_Actions)
                    states.Add((action, action.enabled));
            }
        }

        void Refresh(Schemes schemes)
        {
            var device = actions.CurrentDevice;
            if (player == null || device == null || !device.added) return;
            actions.UpdateAvailableSchemes(device);
            var supported = actions.SupportedSchemes;
            // Prefer the stable group if a scheme was renamed. A deleted
            // scheme's name may already have been reused for another scheme.
            var match = schemes.FirstOrDefault(s => !string.IsNullOrEmpty(group)
                ? s.bindingGroup == group : s.name == previous || s.bindingGroup == previous);
            string selected = match is null ? null :
                supported?.FirstOrDefault(s => s == match.name || s == match.bindingGroup);
            selected ??= actions.DefaultScheme;
            if (string.IsNullOrEmpty(selected)) return;
            actions.SetScheme(selected);
            actions.UpdateAvailableMappings();
            actions.UpdateControlGlyphs();
            player.RefreshSupportedInstruments();
        }

        internal void Apply(bool restore)
        {
            var asset = actions.Asset;
            try
            {
                asset.Disable();
                var schemes = restore ? before : after;
                asset.m_ControlSchemes = schemes;
                foreach (var entry in maps)
                {
                    entry.map.m_Bindings = restore ? entry.before : entry.after;
                    entry.map.OnBindingModified();
                }
                asset.ResolveBindingsIfNecessary();
                Refresh(schemes);
            }
            finally
            {
                foreach (var state in states)
                {
                    if (state.enabled == state.action.enabled) continue;
                    if (state.enabled) state.action.Enable();
                    else state.action.Disable();
                }
            }
        }
    }

    internal static void Push(Manager manager,bool rebuild=false)
    {
        var template=rebuild?manager.CreatePlayerActions():null;
        try { Transfer(manager,template); }
        finally { template?.Dispose(); }
    }

    static void Transfer(Manager manager,PlayerActions template)
    {
        var source = manager?.DefaultActions?.Asset;
        if (source == null || source.m_ControlSchemes == null)
            throw new InvalidOperationException("Stage Tour has not loaded its control schemes.");

        var seen = new HashSet<IntPtr> { source.Pointer };
        var targets = new List<Target>();
        if(template!=null)
        {
            source=template.Asset;
            targets.Add(new Target(source,manager.DefaultActions,null,null));
        }
        void Prepare(Manager.PlayerInputs player, int index, bool midi)
        {
            if (player == null) return;
            if (player._gameplayInputHandler != null)
                throw new InvalidOperationException("Close gameplay before applying controls.");
            var actions = player._actions;
            if (actions?.Asset == null || !seen.Add(actions.Asset.Pointer)) return;
            string selected = null;
            if (actions.CurrentDevice?.added == true)
                selected = midi ? manager.GetPlayerMidiScheme(index) : manager.GetPlayerInputScheme(index);
            targets.Add(new Target(source, actions, player, selected));
        }

        var slots = manager._playerInputs;
        for (int i = 0; i < (slots?.Length ?? 0); ++i)
        {
            var slot = slots[i];
            Prepare(slot?.Item1, i, false);
            Prepare(slot?.Item2, i, true);
        }
        var unassigned = manager._unassignedInputs?._actions;
        if (unassigned?.Asset != null && seen.Add(unassigned.Asset.Pointer))
            targets.Add(new Target(source, unassigned, null, null));

        int started = 0;
        try
        {
            foreach (var target in targets)
            {
                ++started;
                target.Apply(false);
            }
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            for (int i = started - 1; i >= 0; --i)
                try { targets[i].Apply(true); }
                catch (Exception error) { errors.Add(error); }
            if (errors.Count > 1)
                throw new AggregateException("Could not restore all player controls. Restart Stage Tour.", errors);
            throw;
        }
    }
}
