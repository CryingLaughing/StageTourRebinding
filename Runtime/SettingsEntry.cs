// Adapted from STAGE TOUR Custom Songs, Runtime/SettingsEntry.cs.
// https://polyformproject.org/licenses/noncommercial/1.0.0/
// Required Notice: Copyright (c) 2026 STAGE TOUR Custom Songs contributors (https://github.com/CryingLaughing/StageTourCustomSongs)

using System;
using System.Runtime.InteropServices;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP.Hook;
using Gilzoide.FlexUi;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Input;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Menu.Pages;
using RebirthClient.Common.Players;
using RebirthClient.Menu.SettingsMenu;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityObject = UnityEngine.Object;

namespace TourKeys;

internal static class SettingsEntry
{
    internal const string EntryName = "Stage Tour Controls Settings Tab";
    private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("Controls Settings");
    private static Action<bool> openBinding;
    private static Func<bool> bindingIsOpen;
    private static Action<int> navigate;
    private static Action confirm;
    private static Action<int> changeValue;
    private static Func<bool> captureActive;
    private static Func<bool> inSubpage;
    private static Func<bool> otherTabBusy;
    private static Action closeOtherTab;
    private static UnityAction leaveForOtherTab;
    private static Action back;
    private static Action closeSettingsPane;
    private static SettingsMenu settings;
    private static Page settingsPage;
    private static HierarchicalNavGroup sidebarGroup;
    private static ButtonNavigatable bindingTab;
    private static GameObject activePane;
    private static GameObject previousStockPane;
    private static bool paneHasInput;
    private static CanvasGroup lockedSidebar;
    private static bool sidebarRaycasts;
    private static UnityAction submit;
    private static UnityAction preview;
    private static INativeDetour inputDetour;
    private static PageInput originalInput;
    private static readonly PageInput RoutedInput = HandleSettingsInput;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void PageInput(IntPtr page, int player, IntPtr input, IntPtr method);

    internal static bool IsSettingsScreenOpen => settingsPage && settingsPage.IsCurrentPage;
    internal static Transform SettingsPaneTemplate => FindSettings()?._generalSettingsTab?.transform;
    internal static Transform SettingsPaneParent => SettingsPaneTemplate?.parent;
    internal static Transform RowTemplate => SettingsPaneTemplate?.Find("Viewport/Content/CalibrateButton");
    internal static DialogManager NativeDialogManager => FindSettings()?._dialogManager;

    internal static bool HandlesCurrentPageInput => inputDetour is not null &&
        IsSettingsScreenOpen && activePane && activePane.activeInHierarchy;

    internal static void Install(Harmony patches, Action<bool> open, Func<bool> isOpen, Action<int> move,
        Action accept, Action cancel, Action onStockTab, Func<bool> isCapturing, Func<bool> isSubpage,
        Action<int> change = null)
    {
        openBinding = open ?? throw new ArgumentNullException(nameof(open));
        bindingIsOpen = isOpen ?? throw new ArgumentNullException(nameof(isOpen));
        navigate = move ?? throw new ArgumentNullException(nameof(move));
        confirm = accept ?? throw new ArgumentNullException(nameof(accept));
        back = cancel ?? throw new ArgumentNullException(nameof(cancel));
        closeSettingsPane = onStockTab;
        captureActive = isCapturing ?? throw new ArgumentNullException(nameof(isCapturing));
        inSubpage = isSubpage ?? throw new ArgumentNullException(nameof(isSubpage));
        changeValue = change;
        try
        {
            var start = AccessTools.DeclaredMethod(typeof(SettingsMenu), "Start");
            if (start == null)
                throw new MissingMethodException(typeof(SettingsMenu).FullName, "Start");
            patches.Patch(start, postfix: new HarmonyMethod(typeof(SettingsEntry), nameof(AddSettingsTab))
                { priority = Priority.Last, after = new[] { "local.stagetour.customsongs" } });
            var close = new HarmonyMethod(typeof(SettingsEntry), nameof(OnStockTabSelected));
            var guard = new HarmonyMethod(typeof(SettingsEntry), nameof(AllowStockTabSelection));
            foreach (var tabMethod in new[] { nameof(SettingsMenu.ShowGeneralSettings), nameof(SettingsMenu.ShowAudioSettings),
                         nameof(SettingsMenu.ShowGraphicsSettings), nameof(SettingsMenu.ShowAccountSettings),
                         nameof(SettingsMenu.ShowCredits) })
            {
                var show = AccessTools.DeclaredMethod(typeof(SettingsMenu), tabMethod);
                if (show is not null)
                    patches.Patch(show, prefix: guard, postfix: close);
            }
            var disable = AccessTools.DeclaredMethod(typeof(SettingsMenu), "OnDisable");
            if (disable is not null)
                patches.Patch(disable, postfix: new HarmonyMethod(typeof(SettingsEntry), nameof(OnSettingsDisabled)));
            var pop = AccessTools.DeclaredMethod(typeof(PageManager), nameof(PageManager.PopPage));
            if (pop is not null)
                patches.Patch(pop, prefix: new HarmonyMethod(typeof(SettingsEntry), nameof(RouteNavbarBack)));
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not add Controls to Settings: {error.Message}");
        }

        try
        {
            var pageClass = Il2CppClassPointerStore<Page>.NativeClassPtr;
            var handleInput = IL2CPP.il2cpp_class_get_method_from_name(pageClass, nameof(Page.HandleMenuAction), 2);
            if (handleInput == IntPtr.Zero || Marshal.ReadIntPtr(handleInput) == IntPtr.Zero)
                throw new MissingMethodException(typeof(Page).FullName, nameof(Page.HandleMenuAction));
            inputDetour = INativeDetour.CreateAndApply(Marshal.ReadIntPtr(handleInput), RoutedInput, out originalInput);
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not connect native navigation to Controls: {error.Message}");
        }
    }

    private static SettingsMenu FindSettings()
    {
        if (settings)
            return settings;
        var canvas = GameObject.Find("Menu Canvas");
        var root = canvas ? canvas.transform.Find("SettingsMenu") : null;
        return root ? root.GetComponent<SettingsMenu>() : null;
    }

    private static void AddSettingsTab(SettingsMenu __instance)
    {
        GameObject staging = null;
        GameObject entry = null;
        try
        {
            settings = __instance;
            settingsPage = settings._page;
            var sidebar = settings.transform.Find("SafeZone/Sidebar");
            sidebarGroup = sidebar ? sidebar.GetComponent<HierarchicalNavGroup>() : null;
            if (!sidebarGroup)
                throw new InvalidOperationException("The Settings sidebar navigation group was missing.");
            if (sidebar.Find(EntryName))
                return;

            var template = sidebar.Find("General");
            if (!template || !template.GetComponent<ButtonNavigatable>())
                throw new InvalidOperationException("The General sidebar tab template was missing.");

            // Prepare an inactive clone so the native button never registers its stock listeners.
            staging = new GameObject("Controls Settings Staging");
            staging.SetActive(false);
            entry = UnityObject.Instantiate(template.gameObject, staging.transform, false);
            entry.SetActive(false);
            entry.name = EntryName;

            var button = entry.GetComponent<ButtonNavigatable>();
            var stockButton = entry.GetComponent<ButtonComponent>();
            if (stockButton)
                stockButton.enabled = false;
            button._onSubmit = new Button.ButtonClickedEvent();
            button._onPlayerSubmit = new UnityEvent<Player>();
            button._onHoldSubmit = new UnityEvent<Player>();
            button._onSelected = new UnityEvent();
            preview ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(() => OpenBinding(false)));
            submit ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(() => OpenBinding(true)));
            button.AddOnSelectedListener(preview);
            button.AddOnSubmitListener(submit);

            var label = entry.transform.Find("ButtonText");
            var text = label ? label.GetComponent<TextMeshProUGUI>() : null;
            if (!text)
                throw new InvalidOperationException("The General sidebar tab label was missing.");
            var localize = label.GetComponent<LocalizeText>();
            if (localize)
                localize.enabled = false;
            text.text = "Controls";

            entry.transform.SetParent(sidebar, false);
            var songs = sidebar.Find("Stage Tour Custom Songs Settings Tab");
            entry.transform.SetSiblingIndex((songs ? songs : template).GetSiblingIndex() + 1);
            entry.SetActive(true);
            sidebarGroup.SetHierarchyDirty();
            sidebar.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
            bindingTab = button;
            entry = null;
            if (songs)
                ConnectCustomSongs(songs.GetComponent<ButtonNavigatable>());
        }
        catch (Exception error)
        {
            if (entry)
            {
                entry.SetActive(false);
                UnityObject.Destroy(entry);
            }
            Log.LogWarning($"Could not add Controls to the Settings sidebar: {error.Message}");
        }
        finally
        {
            if (staging)
                UnityObject.Destroy(staging);
        }
    }

    // Each plugin owns its own open/close state. Close the other pane through its
    // normal callbacks so it restores its stock tab and releases its inputs.
    private static void ConnectCustomSongs(ButtonNavigatable songs)
    {
        if (!songs) return;
        try
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var menu = assembly.GetType("StageTourCustomSongs.LibraryMenu", false);
                if (menu == null) continue;
                var check = AccessTools.PropertyGetter(menu, "IsScanBlockingSettings");
                var close = AccessTools.DeclaredMethod(menu, "CloseSettingsPane");
                if (check != null) otherTabBusy = (Func<bool>)check.CreateDelegate(typeof(Func<bool>));
                if (close != null) closeOtherTab = (Action)close.CreateDelegate(typeof(Action));
                break;
            }

            leaveForOtherTab ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(() =>
            {
                if (settings && !captureActive())
                    LeavePane(settings, restoreStockPane: true);
            }));
            songs.AddOnSelectedListener(leaveForOtherTab);
            songs.AddOnSubmitListener(leaveForOtherTab);
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not connect to the optional Custom Songs tab: {error.Message}");
        }
    }

    internal static void ShowBindingPane(GameObject pane, bool focus)
    {
        if (!pane || !IsSettingsScreenOpen)
            return;
        if (!activePane)
        {
            previousStockPane = null;
            foreach (var stock in new[] { settings._generalSettingsTab, settings._audioSettingsTab, settings._graphicsSettingsTab,
                         settings._accountSettingsTab, settings._creditsTab })
            {
                if (!stock || !stock.activeSelf)
                    continue;
                previousStockPane ??= stock;
                stock.SetActive(false);
            }
        }
        else if (activePane.Pointer != pane.Pointer)
            activePane.SetActive(false);

        activePane = pane;
        pane.SetActive(true);
        paneHasInput = false;
        SelectControlsTab();
        if (focus)
            FocusBindingPane();
    }

    // A direct submit can arrive without the usual pointer hover. Keep the
    // native sidebar selection aligned with the visible pane in both cases.
    private static void SelectControlsTab()
    {
        if (sidebarGroup && bindingTab && sidebarGroup.SelectedNavigatable?.Pointer != bindingTab.Pointer)
            sidebarGroup.SelectNavigatable(bindingTab, true, SelectionOrigin.Programmatically);
    }

    internal static void HideBindingPane(GameObject pane)
    {
        if (!pane || !activePane || activePane.Pointer != pane.Pointer)
            return;
        SetCaptureLock(false);
        activePane = null;
        paneHasInput = false;
        pane.SetActive(false);
        if (IsSettingsScreenOpen && previousStockPane)
            previousStockPane.SetActive(true);
        previousStockPane = null;
    }

    internal static void FocusBindingPane()
    {
        if (!activePane) return;
        SelectControlsTab();
        paneHasInput = true;
        var group = activePane.GetComponentInChildren<HierarchicalNavGroup>();
        if (group)
            group.Focus();
    }

    internal static void ReturnToBindingTab()
    {
        paneHasInput = false;
        if (sidebarGroup && bindingTab)
            sidebarGroup.SelectNavigatable(bindingTab, true, SelectionOrigin.Programmatically);
    }

    internal static void SetCaptureLock(bool locked)
    {
        if (locked)
        {
            if (!lockedSidebar && sidebarGroup && activePane)
            {
                lockedSidebar = sidebarGroup.GetComponent<CanvasGroup>() ?? sidebarGroup.gameObject.AddComponent<CanvasGroup>();
                sidebarRaycasts = lockedSidebar.blocksRaycasts;
                lockedSidebar.blocksRaycasts = false;
                FocusBindingPane();
            }
        }
        else if (lockedSidebar)
        {
            lockedSidebar.blocksRaycasts = sidebarRaycasts;
            lockedSidebar = null;
        }
    }

    private static bool AllowStockTabSelection(SettingsMenu __instance) =>
        !activePane || !captureActive() || !settings || __instance.Pointer != settings.Pointer;

    private static void OnStockTabSelected(SettingsMenu __instance)
    {
        if (AllowStockTabSelection(__instance))
            LeavePane(__instance, restoreStockPane: false);
    }

    private static bool RouteNavbarBack(PageManager __instance)
    {
        if (!activePane || !bindingIsOpen() || !IsSettingsScreenOpen || !__instance.CurrentPage || __instance.CurrentPage.Pointer != settingsPage.Pointer)
            return true;
        if (captureActive())
            return false;
        if (!inSubpage() && !paneHasInput)
            return true;
        back();
        return false;
    }

    private static void OnSettingsDisabled(SettingsMenu __instance) => LeavePane(__instance, restoreStockPane: true);

    private static void LeavePane(SettingsMenu instance, bool restoreStockPane)
    {
        if (!settings || settings.Pointer != instance.Pointer || !activePane)
        {
            if (settings && settings.Pointer == instance.Pointer)
                closeSettingsPane?.Invoke();
            return;
        }
        var leaving = activePane;
        var previous = previousStockPane;
        SetCaptureLock(false);
        activePane = null;
        paneHasInput = false;
        previousStockPane = null;
        try
        {
            leaving.SetActive(false);
            if (restoreStockPane && previous)
                previous.SetActive(true);
            closeSettingsPane?.Invoke();
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not close the Controls pane: {error.Message}");
        }
    }

    private static void HandleSettingsInput(IntPtr page, int player, IntPtr input, IntPtr method)
    {
        var captured = false;
        try
        {
            if (page == IntPtr.Zero || input == IntPtr.Zero || !bindingIsOpen())
                return;
            if (!IsSettingsScreenOpen || settingsPage.Pointer != page || !activePane || !activePane.activeInHierarchy)
                return;

            // MenuInput contains an IL2CPP object reference. The game passes the
            // unboxed value by reference, so read its action and state from the native struct.
            var action = (MenuAction)Marshal.ReadByte(input, 0x10);
            var state = (MenuInputState)Marshal.ReadInt32(input, 0x14);
            var dialogs = NativeDialogManager;
            if (dialogs && dialogs.IsDialogOpen)
                return;
            if (captureActive())
            {
                // The capture reader handles physical input, including Cancel.
                captured = true;
                return;
            }
            if (action == MenuAction.Red && state == MenuInputState.Press && inSubpage())
            {
                captured = true;
                back();
                return;
            }
            if (!paneHasInput)
            {
                var focused = settingsPage._navManager?.FocusedNavGroup;
                if (sidebarGroup && bindingTab && focused && focused.Pointer == sidebarGroup.Pointer
                    && sidebarGroup.SelectedNavigatable?.Pointer == bindingTab.Pointer
                    && action == MenuAction.Right && state == MenuInputState.Press)
                {
                    captured = true;
                    FocusBindingPane();
                }
                return;
            }

            captured = true;
            switch (action)
            {
                case MenuAction.Left when state == MenuInputState.Press:
                    if (changeValue == null) ReturnToBindingTab();
                    else changeValue(-1);
                    break;
                case MenuAction.Right when state == MenuInputState.Press:
                    changeValue?.Invoke(1);
                    break;
                case MenuAction.Up when state is MenuInputState.Press or MenuInputState.Repeat:
                    navigate(-1);
                    break;
                case MenuAction.Down when state is MenuInputState.Press or MenuInputState.Repeat:
                    navigate(1);
                    break;
                case MenuAction.Green when state == MenuInputState.Press:
                    confirm();
                    break;
                case MenuAction.Red when state == MenuInputState.Press:
                    back();
                    break;
            }
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not process Controls menu input: {error.Message}");
        }
        finally
        {
            if (!captured)
                originalInput(page, player, input, method);
        }
    }

    private static void OpenBinding(bool focus)
    {
        try
        {
            if (activePane && focus)
                FocusBindingPane();
            else if (!activePane && otherTabBusy?.Invoke() != true)
            {
                closeOtherTab?.Invoke();
                openBinding(focus);
            }
        }
        catch (Exception error)
        {
            Log.LogWarning($"Could not open the Controls pane: {error.Message}");
        }
    }
}
