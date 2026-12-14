using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Menu.Bindings;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Editing = RebirthClient.Common.Input.InputActionExtensions;

namespace TourKeys;

internal static class EditorInput
{
    static BindingsPage editor;
    static float quietUntil;

    internal static void Install(Harmony h)
    {
        void Before(Type type, string name, string method) =>
            h.Patch(AccessTools.DeclaredMethod(type, name), prefix: new HarmonyMethod(typeof(EditorInput), method));
        Before(typeof(BindingsPage), nameof(BindingsPage.OnEnable), nameof(Open));
        Before(typeof(BindingsPage), nameof(BindingsPage.OnDisable), nameof(Close));
        h.Patch(AccessTools.DeclaredMethod(typeof(BindingsPage), nameof(BindingsPage.SetInputDevice)),
            postfix: new HarmonyMethod(typeof(EditorInput), nameof(Selected)));
        h.Patch(AccessTools.DeclaredMethod(typeof(BindingsPage), nameof(BindingsPage.DevicePromptFinished)),
            postfix: new HarmonyMethod(typeof(EditorInput), nameof(Selected)));
        Before(typeof(ButtonNavigatable), nameof(ButtonNavigatable.OnSubmit), nameof(Submit));
        Before(typeof(BindingNavItem), nameof(BindingNavItem.OnSubmit), nameof(Submit));
        Before(typeof(NavGroup), nameof(NavGroup.Jump), nameof(Move));
        Before(typeof(ActionNavItem), nameof(ActionNavItem.OnSubmit), nameof(Choose));
    }

    static void Open(BindingsPage __instance)
    {
        editor = __instance;
        quietUntil = 0;
        // Only the editor's automatic device picker. Leave join, calibration
        // matching and the timed capture of individual bindings alone.
        editor._requiredInputCount = 1;
    }

    static void Close(BindingsPage __instance)
    {
        if (editor?.Pointer == __instance.Pointer) editor = null;
    }

    static void Selected(BindingsPage __instance, InputDevice __0)
    {
        if (editor?.Pointer != __instance.Pointer || __0 == null ||
            __instance.SelectedDevice?.Pointer != __0.Pointer) return;
        // A fret used for detection can also submit the highlighted Back
        // button when the dialog closes. Absorb the hand-off and a double tap.
        quietUntil = Time.unscaledTime + .35f;
        __instance._page.ResetInput();
    }

    static bool Submit(Navigatable __instance, ref bool __result)
    {
        if (editor is null || Time.unscaledTime >= quietUntil || !editor ||
            !__instance.transform.IsChildOf(editor.transform)) return true;
        __result = true;
        return false;
    }

    // The native list stores the action and each assignment consecutively.
    // Keep the native scroller, wrapping rules and mouse targets. Only change
    // the destination of a single vertical navigation step on this list.
    static bool Move(NavGroup __instance, ref int __0, bool __1, SelectionOrigin __2, ref bool __result)
    {
        if (editor is null || __2 != SelectionOrigin.Navigation || (__0 != 1 && __0 != -1)) return true;
        if (quietUntil > 0 && __instance.transform.IsChildOf(editor.transform)) quietUntil = 0;
        var list = editor._bindingsList;
        if (!list || list.NavGroup?.Pointer != __instance.Pointer) return true;
        var rows = list._bindingsData;
        int count = rows?.Count ?? 0;
        int origin = list.NavGroup.SelectedElement;
        if ((uint)origin >= count || count != list.NavGroup.ElementCount) return true;
        int index = origin;
        for (int n = 1; n < count; n++)
        {
            index += __0;
            if (index < 0 || index >= count)
            {
                if (!__1) break;
                index = index < 0 ? count - 1 : 0;
            }
            if (rows[index].BindingIndex >= 0 || rows[index].Action?.Pointer == rows[origin].Action?.Pointer)
                continue;
            __0 = index - origin;
            return true;
        }
        __result = false;
        return false;
    }

    static bool Choose(ActionNavItem __instance, ref bool __result)
    {
        if (!Submit(__instance, ref __result)) return false;
        var page = __instance._page;
        var action = __instance._action;
        if (!page || editor?.Pointer != page.Pointer || action == null || page._dialogManager.IsDialogOpen)
            return true;
        string group = SchemeStore.Selected(page)?.bindingGroup;
        if (!Scheme.Custom(group)) return true;
        var rows = page._bindingsList._bindingsData;
        var choices = new List<(int index, string text, string path)>();
        for (int i = 0; i < rows.Count; ++i)
        {
            var row = rows[i];
            int index = row.BindingIndex;
            if (index < 0 || row.Action?.Pointer != action.Pointer) continue;
            string path = action.bindings[index].effectivePath;
            string label = page.LocalizeBinding(action, index);
            choices.Add((index, string.IsNullOrWhiteSpace(label) ? path : label, path));
        }
        // Let the existing Add New Binding prompt handle an empty action.
        if (choices.Count == 0) return true;
        var device = page.SelectedDevice;
        bool Current() => page && page.isActiveAndEnabled && page._page.IsCurrentPage &&
            device?.added == true && page.SelectedDevice?.Pointer == device.Pointer &&
            page.SelectedActionMap?.Pointer == action.actionMap?.Pointer &&
            SchemeStore.Selected(page)?.bindingGroup == group;

        // Use the same native list as the device picker. Add the individual
        // assignments as buttons so a guitar never needs Left or Right.
        var empty = new Il2CppSystem.Collections.Generic.List<InputDevice>();
        var dialog = page._dialogManager.SpawnListDialog<InputDevice>(Editing.GetLocalizedName(action),
            "Choose an input to edit or remove, or add a new binding.",
            empty.Cast<Il2CppSystem.Collections.Generic.IEnumerable<InputDevice>>(), null, null,
            "Cancel", DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d => d.Dismiss())));
        void Option(string text, Action run) => dialog.SpawnListButton(text,
            DelegateSupport.ConvertDelegate<UnityAction>((Action)(() =>
            {
                if (!dialog || !dialog.isActiveAndEnabled) return;
                dialog.Dismiss();
                if (Current()) run();
            })));
        foreach (var choice in choices)
            Option(choice.text, () =>
            {
                var bindings = action.bindings;
                if (choice.index < bindings.Count && bindings[choice.index].effectivePath == choice.path)
                    page.PromptEditBinding(action, choice.index);
            });
        Option("Add New Binding", () => page.PromptAddNewBinding(action));
        __result = true;
        return false;
    }
}
