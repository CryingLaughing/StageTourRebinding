using System;
using System.Collections;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common;
using RebirthClient.Common.Input.Actions;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Localization;
using RebirthClient.Menu.Bindings;
using UnityEngine;
using UnityEngine.InputSystem;
using Editing = RebirthClient.Common.Input.InputActionExtensions;

namespace TourKeys;

internal static class BindingSafety
{
    private static BindingsPage editor;

    internal static void Install(Harmony patches)
    {
        // Only intercept confirmations from the editor's three text dialogs.
        // Leave all unrelated text fields and the game's scheme loading alone.
        void Before(Type type, string method, string prefix) =>
            patches.Patch(AccessTools.DeclaredMethod(type, method),
                prefix: new HarmonyMethod(typeof(BindingSafety), prefix));

        Before(typeof(BindingsPage), "_PromptNewScheme_b__46_0", nameof(Create));
        Before(typeof(BindingsPage.__c__DisplayClass48_0), "_PromptCopyScheme_b__0", nameof(Create));
        Before(typeof(BindingsPage.__c__DisplayClass49_0), "_PromptRenameScheme_b__0", nameof(Rename));
        Before(typeof(BindingsPage), nameof(BindingsPage.StartRebindOperation), nameof(Begin));
        Before(typeof(PlayerRebindingOperation), nameof(PlayerRebindingOperation.OnApplyBinding), nameof(Check));
    }

    private static string Text(string key, string fallback) =>
        LocalizationManager.TryGetLocalizedKey(key, out string value) && !string.IsNullOrWhiteSpace(value) &&
        value != key ? value : fallback;

    private static bool Create(TextEntryDialog __0) => Validate(__0, null);

    // The shipped rename callback recreates the scheme but leaves the editor
    // on the removed entry. Keep its original group and all its binding IDs.
    private static bool Rename(BindingsPage.__c__DisplayClass49_0 __instance, TextEntryDialog __0)
    {
        var page=SchemeTools.RenamePage;
        string group=__instance.controlScheme.bindingGroup;
        if(!Validate(__0,__instance.controlScheme) || !page || !page.isActiveAndEnabled ||
            SchemeStore.Selected(page)?.bindingGroup!=group)return false;
        var schemes=GlobalVariables.Input.DefaultActions.Asset.m_ControlSchemes;
        for(int i=0;i<schemes.Length;i++)
        {
            var updated=schemes[i];
            if(updated.bindingGroup!=group)continue;
            updated.SetNameAndBindingGroup(__0.InputField.text,group);
            schemes[i]=updated;
            var list=page._supportedSchemes;
            for(int j=0;j<list.Length;j++)if(list[j].bindingGroup==group)list[j]=updated;
            __0.Dismiss();
            page.SetControlScheme(updated);
            page.Refresh();
            break;
        }
        return false;
    }

    private static bool Validate(TextEntryDialog dialog, InputControlScheme target)
    {
        if (!dialog || !dialog.InputField) return false;
        var field = dialog.InputField;
        bool Reject(string message)
        {
            if (dialog._descriptionText) dialog._descriptionText.text = message;
            field.Select();
            field.ActivateInputField();
            return false;
        }

        try
        {
            string original = field.text ?? "";
            string name = original.Trim().Normalize();
            if (name.Length == 0 || name.Length > 64 || original.Any(char.IsControl) ||
                name.Contains('<') || name.Contains('>'))
                return Reject("Use 1–64 characters without line breaks or angle brackets.");
            string group = target?.bindingGroup;
            if (target is not null && !Scheme.Custom(group))
                return Reject(Text("Menu.BindingsList.ReadOnlyControlScheme.Description",
                    "This scheme is read-only. Make a copy to change it."));
            var schemes = GlobalVariables.Input.DefaultActions.Asset.m_ControlSchemes;
            int custom = 0;
            bool found = target is null;
            bool Matches(string other) => !string.IsNullOrWhiteSpace(other) &&
                name.Equals(other.Trim().Normalize(), StringComparison.OrdinalIgnoreCase);
            foreach (var scheme in schemes)
            {
                bool user = Scheme.Custom(scheme.bindingGroup);
                if (user) custom++;
                if (target is not null && scheme.bindingGroup == group)
                {
                    found = true;
                    continue;
                }
                if (Matches(scheme.name) || Matches(scheme.bindingGroup) ||
                    (!user && Matches(Editing.GetLocalizedName(scheme))))
                    return Reject("That name is already in use. Choose another scheme name.");
            }
            if (!found) return Reject("That scheme is no longer available.");
            if (target is null && custom >= 128)
                return Reject("The scheme list is full. Delete an unused custom scheme first.");
            if (name != original) field.text = name;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not validate this scheme name. " + e.Message);
            return Reject("Could not use that name. Try another name or cancel.");
        }
    }

    private static void Begin(BindingsPage __instance) => editor = __instance;

    private static bool Check(PlayerRebindingOperation __instance, string __1)
    {
        var page = editor;
        if (!page || !page.isActiveAndEnabled || page._rebindOperation?.Pointer != __instance.Pointer)
            return true;
        try
        {
            var scheme = __instance._controlScheme;
            if (scheme is null || !Scheme.Custom(scheme.bindingGroup)) return false;
            var edit = new Edit(page, __instance, __1);
            if (!edit.Current()) {Debug.LogWarning("Binding unchanged. Stale operation "+scheme.bindingGroup+" expected "+SchemeStore.Selected(page)?.bindingGroup);return false;}
            if (!edit.Conflicts()) return true;
            // Let the original completion path release the input operation and
            // dismiss its countdown before presenting the native choice.
            page.StartCoroutine(edit.Prompt().WrapToIl2Cpp());
        }
        catch (Exception e) { Debug.LogWarning("Binding unchanged. " + e.Message); }
        return false;
    }

    private sealed class Edit
    {
        private readonly BindingsPage page;
        private readonly InputDevice device;
        private readonly InputControlScheme scheme;
        private readonly InputAction action;
        private readonly InputActionMap map;
        private readonly int index;
        private readonly string path, oldPath;
        private readonly IntPtr rows;
        private string inputLabel;
        private InputAction other;
        private int otherIndex, count;
        private bool duplicate, swap, resolved;

        internal Edit(BindingsPage page, PlayerRebindingOperation operation, string path)
        {
            this.page = page;
            this.path = path;
            device = operation._device;
            scheme = operation._controlScheme;
            action = operation._action;
            map = action.actionMap;
            rows = map.m_Bindings?.Pointer ?? IntPtr.Zero;
            index = operation._bindingIndex;
            if (index < 0) return;
            var binding = action.bindings[index];
            if (!Belongs(binding)) throw new InvalidOperationException("The selected binding has changed.");
            oldPath = binding.effectivePath;
            swap = !binding.isPartOfComposite && binding.groups == scheme.bindingGroup &&
                !string.IsNullOrEmpty(oldPath);
        }

        internal bool Current()
        {
            if (!page || !page.isActiveAndEnabled || !page._page.IsCurrentPage ||
                device == null || !device.added || !device.enabled ||
                page.SelectedDevice?.Pointer != device.Pointer || page.SelectedActionMap?.Pointer != map.Pointer ||
                (map.m_Bindings?.Pointer ?? IntPtr.Zero) != rows) return false;
            return SchemeStore.Selected(page)?.bindingGroup == scheme.bindingGroup;
        }

        private bool Belongs(InputBinding binding) => !binding.isComposite &&
            Array.IndexOf((binding.groups ?? "").Split(';'), scheme.bindingGroup) >= 0;

        // Resolve aliases on this specific device. Identical names on a second
        // device, or controls bound in another action map, are not conflicts.
        internal bool Conflicts()
        {
            var control = InputControlPath.TryFindControl(device, path, 0);
            if (control == null || control.device.Pointer != device.Pointer)
                throw new InvalidOperationException("The selected input could not be resolved.");
            inputLabel = control.displayName ?? control.name;
            var old = swap ? InputControlPath.TryFindControl(device, oldPath, 0) : null;
            if (old == null) swap = false;
            foreach (var candidate in map.m_Actions)
            {
                var bindings = candidate.bindings;
                for (int i = 0; i < bindings.Count; ++i)
                {
                    if (candidate.Pointer == action.Pointer && i == index) continue;
                    var binding = bindings[i];
                    if (!Belongs(binding) || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    var bound = InputControlPath.TryFindControl(device, binding.effectivePath, 0);
                    if (bound == null) continue;
                    if (swap && old.Pointer == bound.Pointer) swap = false;
                    if (bound.Pointer != control.Pointer) continue;
                    if (candidate.Pointer == action.Pointer) duplicate = true;
                    if (binding.isPartOfComposite || binding.groups != scheme.bindingGroup) swap = false;
                    count++;
                    other = candidate;
                    otherIndex = i;
                }
            }
            swap &= count == 1 && !duplicate;
            return count > 0;
        }

        internal IEnumerator Prompt()
        {
            yield return null;
            try
            {
                if (!Current() || page._dialogManager.IsDialogOpen) yield break;
                var manager = page._dialogManager;
                string label = Editing.GetLocalizedName(action);
                string cancel = Text("Menu.Common.Cancel", "Cancel");
                if (duplicate)
                {
                    manager.SpawnOneButtonDialog("Input already assigned",
                        $"{inputLabel} is already assigned to {label}. No bindings changed.", "OK", Button(null));
                    yield break;
                }
                string assigned = count == 1 ? Editing.GetLocalizedName(other) : $"{count} actions";
                string details = $"{inputLabel} is already assigned to {assigned}. Use it for {label} too?";
                if (swap)
                    manager.SpawnThreeButtonDialog("Input already assigned", details,
                        "Swap inputs", Button(() => Apply(true)), "Keep both", Button(() => Apply(false)),
                        cancel, Button(null));
                else
                    manager.SpawnTwoButtonDialog("Input already assigned", details,
                        "Keep both", Button(() => Apply(false)), cancel, Button(null));
            }
            catch (Exception e) { Debug.LogWarning("Could not show the binding conflict. " + e.Message); }
        }

        private Il2CppSystem.Action<Dialog> Button(Action choice) =>
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(dialog =>
            {
                if (resolved || !dialog || !dialog.isActiveAndEnabled) return;
                var stack = dialog.DialogManager._dialogsOpen;
                if (stack.Count == 0 || stack[stack.Count - 1].Pointer != dialog.Pointer) return;
                resolved = true;
                try
                {
                    dialog.Dismiss();
                    if (choice != null && Current()) choice();
                }
                catch (Exception e) { Debug.LogWarning("Could not finish the binding edit. " + e.Message); }
            }));

        private bool Assigned(InputAction target, string expected)
        {
            var bindings = target.bindings;
            for (int i = 0; i < bindings.Count; ++i)
            {
                var binding = bindings[i];
                if (Belongs(binding) && string.Equals(binding.effectivePath, expected, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void Apply(bool exchange)
        {
            // The native helpers edit this map in place. Preserve the whole
            // value array so the first half of a swap can never be left behind.
            var snapshot = new Il2CppReferenceArray<InputBinding>(map.m_Bindings.ToArray());
            try
            {
                if (exchange) Editing.ChangeBindingOnScheme(other, otherIndex, scheme, oldPath);
                if (index < 0) Editing.AddBindingToScheme(action, scheme, path);
                else Editing.ChangeBindingOnScheme(action, index, scheme, path);
                if (!Assigned(action, path) || (exchange && (!Assigned(other, oldPath) || Assigned(other, path))))
                    throw new InvalidOperationException("Binding verification failed. Restored the previous assignments.");
                page.Refresh();
            }
            catch
            {
                map.m_Bindings = snapshot;
                map.OnBindingModified();
                page.Refresh();
                throw;
            }
        }
    }
}
