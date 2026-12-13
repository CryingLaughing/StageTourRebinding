// Adapted from STAGE TOUR Custom Songs, Runtime/SettingsEntry.cs.
// https://polyformproject.org/licenses/noncommercial/1.0.0/
// Required Notice: Copyright (c) 2026 STAGE TOUR Custom Songs contributors (https://github.com/CryingLaughing/StageTourCustomSongs)

using System;
using System.Collections.Generic;
using System.Linq;
using Gilzoide.FlexUi;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Input;
using RebirthClient.Common.Input.Actions;
using RebirthCommon.Info;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Pages;
using RebirthClient.Common.Players;
using RebirthClient.Menu.Bindings;
using RebirthClient.Menu.SettingsMenu;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TourKeys;

internal static partial class SettingsEntry
{
    internal const string EntryName = "Stage Tour Controls Settings Tab";
    internal const string PaneName = "Stage Tour Controls Preview";
    private static SettingsMenu settings;
    private static Page editor;
    private static HierarchicalNavGroup sidebar;
    private static ButtonNavigatable tab;
    private static GameObject preview, previous;
    private static TMP_Text tabText, title;
    private static Transform content, rowTemplate;
    private static readonly List<PreviewLine> rows = new();
    private static UnityAction select, submit, leave;
    private static bool returning;
    private static Il2CppSystem.Action<Player, int> playerChanged;

    internal static void Install(Harmony patches)
    {
        try
        {
            void After(string method, string handler)
            {
                var target = AccessTools.DeclaredMethod(typeof(SettingsMenu), method)
                    ?? throw new MissingMethodException(typeof(SettingsMenu).FullName, method);
                patches.Patch(target, postfix: new HarmonyMethod(typeof(SettingsEntry), handler)
                    { priority = Priority.Last, after = new[] { "local.stagetour.customsongs" } });
            }

            foreach (var show in new[] { nameof(SettingsMenu.ShowGeneralSettings), nameof(SettingsMenu.ShowAudioSettings),
                         nameof(SettingsMenu.ShowGraphicsSettings), nameof(SettingsMenu.ShowAccountSettings),
                         nameof(SettingsMenu.ShowCredits) })
                After(show, nameof(StockTab));
            After("OnDisable", nameof(Disabled));
            After("OnEnable", nameof(Enabled));
            After("OnLanguageChanged", nameof(UpdateTitle));
            After("OnDestroy", nameof(Teardown));
            After("Start", nameof(AddTab));
            InstallInstruments(patches);
        }
        catch (Exception e) { Warn(e); }
    }

    private static void Warn(Exception error) =>
        Debug.LogWarning("Controls shortcut unavailable in Settings: " + error.Message);

    // Retain the stock look and navigation, replacing all template actions
    // before a clone is activated. The originals must never run on this tab.
    private static ButtonNavigatable ButtonFor(Transform root, UnityAction action)
    {
        var button = root.GetComponent<ButtonNavigatable>();
        var component = root.GetComponent<ButtonComponent>();
        if (component) component.enabled = false;
        button._onSubmit = new Button.ButtonClickedEvent();
        button._onPlayerSubmit = new UnityEvent<Player>();
        button._onHoldSubmit = new UnityEvent<Player>();
        button._onSelected = new UnityEvent();
        button.AddOnSubmitListener(action);
        return button;
    }

    private static TMP_Text Label(Transform root)
    {
        var localize = root.GetComponent<LocalizeText>();
        if (localize) localize.enabled = false;
        return root.GetComponent<TMP_Text>();
    }

    private static void AddTab(SettingsMenu __instance)
    {
        var parent = __instance.transform.Find("SafeZone/Sidebar");
        var destination = __instance.transform.parent.Find("BindingsMenu");
        if (!parent || parent.Find(EntryName) || !destination || !destination.GetComponent<BindingsPage>())
            return;

        GameObject staging = null;
        GameObject entry = null;
        try
        {
            settings = __instance;
            editor = destination.GetComponent<Page>();
            sidebar = parent.GetComponent<HierarchicalNavGroup>();
            if (!editor || !editor.PageConfig || !sidebar) return;
            previous = null;
            returning = false;
            rows.Clear();
            select ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(ShowPreview));
            submit ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(OpenEditor));
            leave ??= DelegateSupport.ConvertDelegate<UnityAction>(new Action(() => Hide(false)));

            staging = new GameObject("Controls Settings Staging");
            staging.SetActive(false);
            var general = parent.Find("General");
            entry = Object.Instantiate(general.gameObject, staging.transform, false);
            entry.SetActive(false);
            entry.name = EntryName;
            tab = ButtonFor(entry.transform, Click(FocusControls));
            tab.AddOnSelectedListener(select);
            tabText = Label(entry.transform.Find("ButtonText"));
            tabText.fontSizeMax = tabText.fontSize;
            tabText.fontSizeMin = 20;
            tabText.enableAutoSizing = true;

            // Credits is the native Settings tab that previews a separate page.
            // It has no settings fields, so cloning it cannot register new settings.
            preview = Object.Instantiate(settings._creditsTab, staging.transform, false);
            preview.SetActive(false);
            preview.name = PaneName;
            var source = settings._generalSettingsTab.transform;
            preview.transform.Find("TitleSection").gameObject.SetActive(false);
            var heading = Object.Instantiate(source.Find("TitleSection"), preview.transform, false);
            heading.name = "Controls Title";
            title = Label(heading.Find("Title"));
            subtitle = Label(heading.Find("Subtitle"));
            subtitle.richText=false;
            subtitle.fontSizeMax=subtitle.fontSize;
            subtitle.fontSizeMin=16;
            subtitle.enableAutoSizing=true;
            subtitle.text=ControlsHint;
            UpdateTitle(settings);

            content = preview.transform.Find("Viewport/Content");
            content.Find("GameObject").gameObject.SetActive(false);
            var stock = source.Find("Viewport/Content");
            rowTemplate = stock.Find("Gameplay Header");
            if (!rowTemplate) throw new InvalidOperationException("Missing Settings header.");
            var launch = Object.Instantiate(stock.Find("CalibrateButton"), content, false);
            launch.name = "Control Configuration";
            configure = ButtonFor(launch,submit);
            launch.Find("Text").GetComponent<LocalizeText>()._localizationKey = "Menu.SplashScreen.ControlConfiguration";
            SetupInstruments(stock);

            preview.transform.SetParent(settings._generalSettingsTab.transform.parent, false);
            entry.transform.SetParent(parent, false);
            var songs = parent.Find("Stage Tour Custom Songs Settings Tab");
            entry.transform.SetSiblingIndex((songs ? songs : general).GetSiblingIndex() + 1);
            entry.SetActive(true);
            sidebar.SetHierarchyDirty();
            parent.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
            if (songs && songs.GetComponent<ButtonNavigatable>() is { } other)
            {
                other.AddOnSelectedListener(leave);
                other.AddOnSubmitListener(leave);
            }
            var manager = settings.GetComponentInParent<MenuManager>(true);
            if (manager)
            {
                playerChanged ??= DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Player, int>>(
                    new Action<Player, int>((_, _) => UpdatePlayers()));
                manager.add_PlayerAdded(playerChanged);
                manager.add_PlayerRemoved(playerChanged);
                manager.add_PlayerDeviceChanged(playerChanged);
            }
        }
        catch (Exception e)
        {
            if (entry) { entry.SetActive(false); Object.Destroy(entry); }
            if (preview) Object.Destroy(preview);
            Warn(e);
        }
        finally { if (staging) Object.Destroy(staging); }
    }

    private static void Teardown(SettingsMenu __instance)
    {
        if (!settings || settings.Pointer != __instance.Pointer) return;
        var manager = settings.GetComponentInParent<MenuManager>(true);
        if (manager && playerChanged != null)
        {
            manager.remove_PlayerAdded(playerChanged);
            manager.remove_PlayerRemoved(playerChanged);
            manager.remove_PlayerDeviceChanged(playerChanged);
        }
        rows.Clear();
        ResetInstruments();
        settings = null;
    }

    private static void UpdateTitle(SettingsMenu __instance)
    {
        if (!settings || __instance.Pointer != settings.Pointer || !tabText || !title) return;
        var label = "Controls";
        if (LocalizationManager.Language?.Code != "en-US" &&
            LocalizationManager.TryGetLocalizedKey("Menu.BindingsList", out string localized) &&
            !string.IsNullOrWhiteSpace(localized))
            label = localized;
        tabText.text = label;
        if(screen==ScreenMode.Controls) title.text=label;
    }

    private static void ShowPreview()
    {
        if (!settings || !settings.isActiveAndEnabled || !preview || !tab) return;
        try
        {
            if (!preview.activeSelf)
            {
                previous = null;
                foreach (var pane in new[] { settings._generalSettingsTab, settings._audioSettingsTab,
                             settings._graphicsSettingsTab, settings._accountSettingsTab, settings._creditsTab })
                    if (pane && pane.activeSelf) { previous = pane; break; }

                // If another plugin owns the panel, let the normal tab change
                // close it. A blocked change must leave that panel untouched.
                if (!previous)
                {
                    settings.ShowGeneralSettings();
                    if (!settings._generalSettingsTab.activeSelf) return;
                    previous = settings._generalSettingsTab;
                }
                previous.SetActive(false);
                preview.SetActive(true);
            }
            UpdatePlayers();
        }
        catch (Exception e) { Hide(true); Warn(e); }
    }

    internal static void UpdatePlayers()
    {
        if (!settings || !preview || !preview.activeInHierarchy) return;
        try
        {
            if(screen==ScreenMode.Controls) RefreshPlayers();
            else redraw=true;
        }
        catch (Exception e)
        {
            // The shortcut remains usable if the optional summary is unavailable.
            foreach (var row in rows) if (row.Root) row.Root.gameObject.SetActive(false);
            Debug.LogWarning("Controls could not read player assignments: " + e.Message);
        }
    }

    // Keep the native header's FlexLayout slot. Its stock heading is too large
    // for an assignment, so use the Settings subtitle as a compact column label.
    private sealed class PreviewLine
    {
        internal readonly Transform Root;
        private readonly TMP_Text name, value, player, scheme;
        private readonly Image icon, badge, instrument, keycap;

        internal PreviewLine()
        {
            Root = Object.Instantiate(rowTemplate, content, false);
            Root.name = "Controls Assignment";
            Label(Root).enabled = false;
            badge = ControlsArt.Picture(Root,"Player",null);
            instrument = ControlsArt.Picture(Root,"Instrument",null);
            keycap = ControlsArt.Picture(Root,"Key",ControlsArt.KeySprite);
            var heading = settings._generalSettingsTab.transform.Find("TitleSection");
            TMP_Text Column(TextAlignmentOptions alignment, float size)
            {
                var label = Label(Object.Instantiate(heading.Find("Subtitle"), Root, false));
                label.richText = false;
                label.raycastTarget = false;
                label.characterSpacing = 0;
                label.fontSizeMax = label.fontSize = size;
                label.fontSizeMin = 17;
                label.enableAutoSizing = true;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.alignment = alignment;
                return label;
            }

            player = Column(TextAlignmentOptions.MidlineLeft, 21);
            scheme = Column(TextAlignmentOptions.MidlineRight, 21);
            name = Column(TextAlignmentOptions.MidlineLeft, 25);
            value = Column(TextAlignmentOptions.MidlineRight, 25);
            value.color = name.color = Color.white;
            icon = Object.Instantiate(heading.Find("Icon"), Root, false).GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, .012f, .21f, .065f, .79f);
            Place(player.rectTransform, .015f, .49f, .54f, .95f);
            Place(scheme.rectTransform, .55f, .49f, .985f, .95f);
        }

        private static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal void Show(string left, string right, string heading = null, Sprite action = null,
            int slot = -1, Sprite emblem = null, bool keyboard = false, bool compact = false, string caption=null)
        {
            bool summary = heading != null;
            player.gameObject.SetActive(summary);
            scheme.gameObject.SetActive(summary);
            if (summary)
            {
                player.text = heading;
                scheme.text = caption ?? Text("Input.ControlScheme", "Control Scheme");
            }
            badge.sprite = ControlsArt.Badge(slot);
            badge.enabled = badge.sprite;
            instrument.sprite = emblem;
            instrument.enabled = emblem;
            Place(badge.rectTransform,.011f,.12f,.068f,.88f);
            Place(instrument.rectTransform,.074f,.08f,.139f,.92f);
            Place(player.rectTransform, badge.enabled ? .154f : .015f,.49f,.6f,.99f);
            icon.sprite = action;
            icon.gameObject.SetActive(action);
            float end = compact ? .635f : .985f;
            keycap.enabled = keyboard && keycap.sprite && right.Length <= 4;
            keycap.preserveAspect=false;
            float keyWidth = Math.Max(.05f,.022f+right.Length*.015f);
            Place(keycap.rectTransform,end-keyWidth,.18f,end,.82f);
            Place(name.rectTransform, summary && badge.enabled ? .154f : action ? .08f : .015f, 0,
                compact ? .377f : .545f, summary ? .52f : 1);
            value.color=keycap.enabled ? new Color(.05f,.055f,.095f) : Color.white;
            value.alignment=keycap.enabled ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineRight;
            Place(value.rectTransform,keycap.enabled ? end-keyWidth : compact ? .38f : .55f,0,end,summary ? .52f : 1);
            name.text = left;
            value.text = right;
            Root.gameObject.SetActive(true);
        }
    }

    private static string Text(string key, string fallback) =>
        LocalizationManager.TryGetLocalizedKey(key, out string value) && !string.IsNullOrWhiteSpace(value) &&
        value != key ? value : fallback;

    private static string MapFor(Instrument instrument) => instrument switch
    {
        Instrument.FiveFretGuitar or Instrument.FiveFretRhythm => "FiveFretGuitar",
        Instrument.FourLaneDrums or Instrument.ProDrums => "FourLaneDrums",
        Instrument.FourLanePad => "FourLaneGamepad",
        Instrument.FiveLanePad => "FiveLaneGamepad",
        Instrument.Vocals or Instrument.Harmony => "Vocals",
        _ => null
    };

    private static string AssignedControls(InputAction action, InputDevice device, string group)
    {
        var labels = new List<string>();
        var bindings = action.bindings;
        for (int i = 0; i < bindings.Count; ++i)
        {
            var binding = bindings[i];
            if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath) ||
                Array.IndexOf((binding.groups ?? "").Split(';'), group) < 0) continue;
            var control = InputControlPath.TryFindControl(device, binding.effectivePath, 0);
            if (control == null || control.device.Pointer != device.Pointer) continue;
            string label = action.actionMap?.name=="FourLaneDrums" ? Polish.DrumLabel(binding.effectivePath) : null;
            label ??= control.displayName ?? control.name;
            if (!string.IsNullOrWhiteSpace(label) && !labels.Contains(label)) labels.Add(label);
        }
        return string.Join("   /   ", labels);
    }

    private static void RefreshPlayers()
    {
        ControlsArt.Prepare(settings.transform.parent);
        var input = GlobalVariables.Input;
        var players = GlobalVariables.Players?._players;
        var slots = input?._playerInputs;
        var active = new List<(int Slot, Profile Profile, PlayerActions Actions)>();
        for (int i = 0; i < Math.Min(players?.Length ?? 0, slots?.Length ?? 0); i++)
        {
            var player = players[i]?.TryCast<LocalPlayer>();
            if (player?.Profile == null || player.Profile.IsBot) continue;
            void Add(PlayerActions actions)
            {
                if (actions?.CurrentDevice is { added: true, enabled: true })
                    active.Add((i, player.Profile, actions));
            }
            Add(slots[i]?.Item1?._actions);
            if (input.HasMidiPairing(i)) Add(slots[i]?.Item2?._actions);
        }

        int used = 0;
        var hero = active.Count==1 ? ControlsArt.InstrumentArt(active[0].Profile.Instrument,active[0].Actions.CurrentDevice) : null;
        var illustration = ControlsArt.Picture(preview.transform.Find("Viewport"),"Player Instrument",hero);
        illustration.rectTransform.anchorMin = new Vector2(.67f,.36f);
        illustration.rectTransform.anchorMax = new Vector2(.966f,.78f);
        illustration.rectTransform.offsetMin = illustration.rectTransform.offsetMax = Vector2.zero;
        PreviewLine Next()
        {
            if (used == rows.Count) rows.Add(new PreviewLine());
            return rows[used++];
        }

        // Two action buttons leave seven full rows above the player panels.
        // Reserve one per paired device before spending space on its bindings.
        foreach (var (slot, profile, actions) in active)
        {
            var device = actions.CurrentDevice;
            var token = input.HasMidiPairing(slot) && input.GetPlayerMidiDevice(slot)?.Pointer==device.Pointer
                ? input.GetPlayerMidiScheme(slot) : input.GetPlayerInputScheme(slot);
            var scheme = actions.Asset.m_ControlSchemes.FirstOrDefault(s=>s.name==token || s.bindingGroup==token);
            string label = scheme?.name ?? "";
            if (scheme is not null && !scheme.bindingGroup.StartsWith("custom-", StringComparison.Ordinal))
                label = Text("Input.ControlScheme." + scheme.name, scheme.name.Replace(".Default","").Replace(".", " "));
            var heading = Localize.ToLocalizedName(profile.Instrument);
            if (!ControlsArt.Badge(slot)) heading = $"P{slot + 1}   ·   {heading}";
            Next().Show(InstrumentStore.Name(device) ?? device.displayName ?? device.name, label, heading,
                slot:slot,emblem:ControlsArt.InstrumentBadge(profile.Instrument));

            int remaining = Math.Min(5, 7 / active.Count - 1);
            var mapName = MapFor(profile.Instrument);
            if (remaining <= 0 || mapName == null || scheme is null) continue;
            var map = actions.Asset?.FindActionMap(mapName, false);
            if (map?.m_Actions == null) continue;
            foreach (var action in map.m_Actions)
            {
                var controls = AssignedControls(action, device, scheme.bindingGroup);
                if (controls.Length == 0) continue;
                Next().Show(InputActionExtensions.GetLocalizedName(action), controls,
                    action: InputActionExtensions.GetActionGlyph(action, profile.LeftyFlip),
                    keyboard: device.layout=="Keyboard", compact:hero);
                if (--remaining == 0) break;
            }
        }
        while (used < rows.Count) rows[used++].Root.gameObject.SetActive(false);
        content.GetComponent<HierarchicalNavGroup>()?.SetHierarchyDirty();
        content.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
    }

    private static void OpenEditor()
    {
        if (!settings || !editor || !editor.PageConfig || !settings._page.IsCurrentPage ||
            settings._page.PageManager.Transitioning || settings._dialogManager.IsDialogOpen) return;
        try
        {
            if (!preview.activeSelf)
            {
                sidebar.SelectNavigatable(tab, true, SelectionOrigin.Programmatically);
                if (!preview.activeSelf) ShowPreview();
            }
            if (!preview.activeSelf) return;
            returning = true;
            settings._page.PushPage(editor.PageConfig);
            settings._page.PlaySubmitSound();
        }
        catch (Exception e) { returning = false; Warn(e); }
    }

    private static void Hide(bool restore)
    {
        if (!preview || !preview.activeSelf) return;
        preview.SetActive(false);
        CloseInstruments();
        if (restore && previous) previous.SetActive(true);
        previous = null;
    }

    private static void StockTab(SettingsMenu __instance)
    {
        if (settings && settings.Pointer == __instance.Pointer) Hide(false);
    }

    private static void Disabled(SettingsMenu __instance)
    {
        if (settings && settings.Pointer == __instance.Pointer) Hide(true);
    }

    private static void Enabled(SettingsMenu __instance)
    {
        if (!settings || settings.Pointer != __instance.Pointer || !tab || !returning) return;
        returning = false;
        sidebar.SelectNavigatable(tab, true, SelectionOrigin.Programmatically);
        ShowPreview();
        if(guidedDevice!=null) resumeTiming=true;
    }
}
