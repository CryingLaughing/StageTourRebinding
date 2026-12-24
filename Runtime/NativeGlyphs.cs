using System;
using System.Linq;
using HarmonyLib;
using RebirthClient.Common;
using RebirthClient.Common.Input;
using RebirthClient.Common.Input.Glyphs;
using RebirthClient.Menu.Bindings;
using UnityEngine.InputSystem;

namespace TourKeys;

internal static class NativeGlyphs
{
    internal static void Install(Harmony h)
    {
        var target = AccessTools.Method(typeof(BindingsPage), nameof(BindingsPage.GetBindingGlyph),
            new[] { typeof(InputAction), typeof(int) });
        h.Patch(target, prefix: new HarmonyMethod(typeof(NativeGlyphs), nameof(Resolve)));
    }

    // Editing an inactive scheme must not depend on action.controls. The live
    // action may be filtered to another device or may have no resolved controls.
    private static bool Resolve(BindingsPage __instance, InputAction __0, int __1, ref InputControlGlyph __result)
    {
        var device = __instance.SelectedDevice;
        var scheme = SchemeStore.Selected(__instance);
        var input = GlobalVariables.Input;
        if (__0 == null || device == null || input == null)
            return true;

        var bindings = __0.bindings;
        if ((uint)__1 >= (uint)bindings.Count)
            return true;

        var binding = bindings[__1];
        if(scheme is null || Array.IndexOf((binding.groups??"").Split(';'),scheme.bindingGroup)<0)
            scheme=__instance._supportedSchemes?.FirstOrDefault(c=>Array.IndexOf((binding.groups??"").Split(';'),c.bindingGroup)>=0);
        if(scheme is null)return true;
        var path = binding.effectivePath;
        if (!binding.isComposite && !string.IsNullOrEmpty(path))
        {
            var control = InputControlPath.TryFindControl(device, path, 0);
            if (control != null && control.device.Pointer == device.Pointer && control != device)
            {
                // Stock sources use paths relative to the device, including
                // nested controls like dpad/up. Use the resolved canonical name.
                var prefix = device.path + "/";
                var full = control.path;
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;

                var query = new ControlGlyphQueryData
                {
                    DeviceLayout = device.layout,
                    ControlPath = full.Substring(prefix.Length),
                    ControlScheme = scheme,
                    DevicePlatform = InputDeviceExtensions.GetPlatform(device)
                };
                __result = input.QueryControlGlyph(ref query);
                if (__result != null && !__result.IsEmpty) return false;
                // Some specialised layouts only have artwork on the parent
                // layout named in the binding. Keep the actual device platform.
                int end=path.IndexOf('>');
                if(path.StartsWith("<",StringComparison.Ordinal)&&end>1)
                {
                    string origin=path.Substring(1,end-1);
                    if(origin!=device.layout && origin.IndexOf('*')<0 &&
                        InputSystem.IsFirstLayoutBasedOnSecond(device.layout,origin))
                    {
                        query.DeviceLayout=origin;
                        __result=input.QueryControlGlyph(ref query);
                        if(__result!=null&&!__result.IsEmpty)return false;
                    }
                }
            }
        }

        // This native struct is boxed by IL2CPP. Return the empty value, never
        // a null box. BindingNavItem still renders the stock localized label.
        __result = new InputControlGlyph();
        return false;
    }
}
