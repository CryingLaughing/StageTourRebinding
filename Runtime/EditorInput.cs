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
    static InputAction returnAction;
    static string returnGroup;
    static IntPtr returnDevice;
    static int returnIndex, returnAfter;
    static bool fromAction;

    internal static void WatchMap(Transform root,string mapName)
    {
        var button=root.GetComponent<ButtonNavigatable>();
        if(!button)return;
        button.AddOnSelectedListener(DelegateSupport.ConvertDelegate<UnityAction>((Action)(()=>
        {
            var page=editor;
            if(!page||!page._page.IsCurrentPage||page.SelectedDevice?.added!=true||
                page._dialogManager.IsDialogOpen||page.SelectedActionMap?.name==mapName)return;
            var map=RebirthClient.Common.GlobalVariables.Input.DefaultActions.Asset.FindActionMap(mapName,false);
            if(map==null)return;
            returnAction=null;
            page.SetActionMap(map);
        })));
    }

    static void Track(BindingsPage page,InputAction action,int index)
    {
        if(!editor||!page||editor.Pointer!=page.Pointer||action==null)return;
        returnAction=action;
        returnGroup=SchemeStore.Selected(page)?.bindingGroup;
        returnDevice=page.SelectedDevice?.Pointer??IntPtr.Zero;
        returnIndex=index;
        returnAfter=Time.frameCount+2;
    }

    static void TrackBinding(BindingNavItem __instance)
    {
        fromAction=false;
        Track(__instance._page,__instance._action,__instance._bindingIndex);
    }

    static int width,height;
    static float nextScroll;

    static Camera CameraFor(RectTransform maps)
    {
        var canvas=maps.GetComponentInParent<Canvas>()?.rootCanvas;
        return !canvas||canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
    }

    static void UpdateSidebar()
    {
        if(width!=Screen.width||height!=Screen.height)
        {
            width=Screen.width;
            height=Screen.height;
            ControlsArt.Fit(editor);
        }
        // The six instruments fit at once. Scroll only the action sets
        // while the pointer is over them, leaving the binding scroller alone.
        var mouse=Mouse.current;
        if(mouse==null||Time.unscaledTime<nextScroll)return;
        var delta=mouse.scroll.ReadValue().y;
        if(delta==0||editor._dialogManager.IsDialogOpen||!editor._page.IsCurrentPage)return;
        var maps=editor.transform.Find("Left/Map List")?.GetComponent<RectTransform>();
        if(!maps||!RectTransformUtility.RectangleContainsScreenPoint(maps,mouse.position.ReadValue(),
           CameraFor(maps)))return;
        if(maps.childCount==0)return;
        int current=Array.IndexOf(ControlsArt.Maps,editor.SelectedActionMap?.name);
        int index=Math.Clamp(current+(delta<0?1:-1),0,maps.childCount-1);
        var button=maps.GetChild(index).GetComponent<ButtonNavigatable>();
        if(button&&button.isActiveAndEnabled)button.Select(true,SelectionOrigin.Navigation);
        nextScroll=Time.unscaledTime+.12f;
    }

    internal static void RestoreFocus()
    {
        if(editor is null||!editor)return;
        UpdateSidebar();
        if(returnAction==null||Time.frameCount<returnAfter)return;
        var page=editor;
        if(!page||!page._page.IsCurrentPage||page.SelectedDevice?.Pointer!=returnDevice||
           page.SelectedActionMap?.Pointer!=returnAction.actionMap?.Pointer||
           SchemeStore.Selected(page)?.bindingGroup!=returnGroup)
        { returnAction=null;return; }
        if(page._dialogManager.IsDialogOpen){returnAfter=Time.frameCount+2;return;}
        var list=page._bindingsList;
        var group=list.NavGroup;
        var rows=list._bindingsData;
        if(rows==null||group.ElementCount!=rows.Count)return;
        int target=-1;
        for(int i=0;i<rows.Count;++i)
        {
            var row=rows[i];
            if(row.Action?.Pointer!=returnAction.Pointer)continue;
            if(row.BindingIndex<0)target=i;
            if(!fromAction&&row.BindingIndex==returnIndex){target=i;break;}
        }
        returnAction=null;
        if(target>=0)group.SelectElement(target,true,SelectionOrigin.Programmatically);
    }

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
        Before(typeof(BindingNavItem),nameof(BindingNavItem.OnSubmit),nameof(TrackBinding));
        Before(typeof(NavGroup), nameof(NavGroup.Jump), nameof(Move));
        Before(typeof(ActionNavItem), nameof(ActionNavItem.OnSubmit), nameof(Choose));
    }

    static void Open(BindingsPage __instance)
    {
        editor = __instance;
        width=height=0;
        quietUntil = 0;
        // Only the editor's automatic device picker. Leave join, calibration
        // matching and the timed capture of individual bindings alone.
        editor._requiredInputCount = 1;
    }

    static void Close(BindingsPage __instance)
    {
        if (editor?.Pointer == __instance.Pointer){editor=null;returnAction=null;}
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
        fromAction=true;
        Track(page,action,-1);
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
