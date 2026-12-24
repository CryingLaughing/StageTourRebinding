using System;
using HarmonyLib;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Menu.PlayerPanels;
using System.Collections.Generic;
using System.Linq;
using RebirthClient.Common;
using RebirthClient.Menu.Bindings;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine;

namespace TourKeys;

internal static class Polish
{
    static BindingsList refreshed;
    static BindingsPage listening;
    static int hintFrame;
    static readonly List<(PanelMenu panel,int due)> panels=new();
    static void PlayerPanel(PanelMenu __instance)
    {
        panels.RemoveAll(item=>!item.panel||item.panel.Pointer==__instance.Pointer);
        panels.Add((__instance,Time.frameCount+2));
        PanelLabels(__instance);
    }

    // These two native guest pickers format every name as a localization key,
    // including player-created names. Only replace exact custom-scheme keys.
    static void PanelLabels(PanelMenu panel)
    {
        const string prefix="Input.ControlScheme.";
        var schemes=GlobalVariables.Input?._defaultActions?.Asset?.m_ControlSchemes;
        if(!panel||schemes==null)return;
        foreach(var label in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            var key=label.text;
            if(key?.StartsWith(prefix,StringComparison.Ordinal)==true)
            {
                string name=key.Substring(prefix.Length);
                if(!schemes.Any(s=>s.name==name&&Scheme.Custom(s.bindingGroup)))continue;
                label.text=name;
            }
            else if(key?.StartsWith("Drumkit - Swap Blue/Green",StringComparison.OrdinalIgnoreCase)==true)
                label.text="Swap blue/green cymbals";
            else if(string.IsNullOrWhiteSpace(key))continue;
            label.fontSizeMax=label.enableAutoSizing ? Math.Max(label.fontSizeMax,label.fontSize) : label.fontSize;
            label.fontSizeMin=Math.Min(15f,label.fontSizeMax);
            label.enableAutoSizing=true;
            label.overflowMode=TextOverflowModes.Ellipsis;
        }
    }
    static int layoutFrame;
    static bool updateHeader;
    static void Updated(BindingsList __instance)
    {
        refreshed=__instance;
        layoutFrame=Time.frameCount+2;
        updateHeader=true;
    }
    // Native scrolling recycles both kinds of row. The IL2CPP list provider
    // may inline Initialize, so invalidate the visible group on a pool change.
    static void Recycled(BindingsList __instance)
    {
        refreshed=__instance;
        layoutFrame=Time.frameCount;
    }

    internal static void Tick()
    {
        EditorInput.RestoreFocus();
        ControlsArt.Tick();
        if(listening is not null&&Time.frameCount>=hintFrame)
        {
            var page=listening;
            listening=null;
            if(page&&page._rebindDialog&&page._rebindDialog.isActiveAndEnabled)
            {
                foreach(var text in page.transform.root.GetComponentsInChildren<TMP_Text>(false))
                {
                    if(text.text!="Navbar.")continue;
                    var entry=text.GetComponentInParent<RebirthClient.Common.Menu.NavIcons.NavbarEntry>(true);
                    if(entry)entry.gameObject.SetActive(false);
                    else text.text=string.Empty;
                }
            }
        }
        for(int i=panels.Count-1;i>=0;i--)
        {
            var item=panels[i];
            if(Time.frameCount<item.due)continue;
            panels.RemoveAt(i);
            if(item.panel)PanelLabels(item.panel);
        }
        if(refreshed is null||Time.frameCount<layoutFrame)return;
        var list=refreshed;
        refreshed=null;
        if(!list||!list.isActiveAndEnabled)return;
        SchemeStore.CheckDevice(list._page);
        // The row pool turns over on scroll. Only a list refresh changes
        // the preview, hardware or scheme displayed above the rows.
        if(updateHeader)
        {
            updateHeader=false;
            ControlsArt.Page(list._page);
        }
        foreach(var row in list.GetComponentsInChildren<ActionNavItem>(false))ControlsArt.ActionRow(row);
        foreach(var row in list.GetComponentsInChildren<BindingNavItem>(false))Row(row);
    }

    internal static void Install(Harmony patches)
    {
        ControlsArt.Install(patches);
        foreach(var type in new[]{typeof(ControlSchemePanelMenu),typeof(MidiControlSchemePanelMenu)})
            patches.Patch(AccessTools.DeclaredMethod(type,"OnRefresh"),
                postfix:new HarmonyMethod(typeof(Polish),nameof(PlayerPanel)));
        patches.Patch(AccessTools.Method(typeof(BindingsList), nameof(BindingsList.Refresh)),
            postfix: new HarmonyMethod(typeof(Polish), nameof(Updated)));
        patches.Patch(AccessTools.Method(typeof(BindingsList),
            nameof(BindingsList.RebirthClient_Common_Menu_IDynamicNavProvider_InitializeListItemAt)),
            postfix: new HarmonyMethod(typeof(Polish), nameof(Recycled)));
        patches.Patch(AccessTools.Method(typeof(BindingsPage), nameof(BindingsPage.OnEnable)),
            postfix: new HarmonyMethod(typeof(Polish), nameof(Title)));
        patches.Patch(AccessTools.Method(typeof(BindingsPage), nameof(BindingsPage.StartRebindOperation)),
            postfix: new HarmonyMethod(typeof(Polish), nameof(Prompt)));
        patches.Patch(AccessTools.Method(typeof(BindingNavItem), nameof(BindingNavItem.Initialize),
            new[] { typeof(BindingsPage), typeof(InputAction), typeof(int) }),
            postfix: new HarmonyMethod(typeof(Polish), nameof(Row)));
    }

    internal static string Text(string key, string fallback) =>
        LocalizationManager.TryGetLocalizedKey(key, out string value) &&
        !string.IsNullOrWhiteSpace(value) && value != key ? value : fallback;

    private static void Title(BindingsPage __instance)
    {
        ControlsArt.Page(__instance);
        var container = __instance.transform.Find("MenuBase/Title Container");
        if (!container) return;
        var title = container.Find("Title")?.GetComponent<TMP_Text>();
        var effect = container.Find("Effect Mask/Title Effect")?.GetComponent<TMP_Text>();
        var label = Text("Menu.BindingsList", "Control Bindings");
        if (title) title.text = label;
        // The stock mask clips a repeating line of outlined text.
        if (effect) effect.text = $"{label} {label} {label} {label}";
    }

    private static void Prompt(BindingsPage __instance)
    {
        var dialog = __instance._rebindDialog;
        if (!dialog || !dialog._headerText) return;
        if (dialog._headerText.text == "Menu.ControlPrompt")
            dialog._headerText.text = Text("Menu.BindingsList.ControlPrompt", "Bind a Control");
        // This countdown has no cancel shortcut. The usual Back button can
        // itself be the new input. Hide only the empty native action hint.
        listening=__instance;
        hintFrame=Time.frameCount+2;
    }

    private static void Row(BindingNavItem __instance)
    {
        var label = __instance._value;
        var page = __instance._page;
        if (!label || !page) return;
        var device = page.SelectedDevice?.layout;
        ControlsArt.Binding(__instance);
        if (device == "Keyboard")
        {
            if (ControlsArt.Key(__instance)) return;
            // A keyboard glyph can itself be text. Leave the ordinary label
            // intact if the glyph is hidden, an image or an abbreviation.
            var icon = __instance._icon;
            if (!icon) return;
            foreach(var key in __instance.GetComponentsInChildren<TMP_Text>(false))
                if(key.Pointer!=label.Pointer && key.enabled && key.gameObject.activeSelf &&
                    string.Equals(key.text, label.text, StringComparison.OrdinalIgnoreCase))
                {
                    label.text = string.Empty;
                    break;
                }
        }
        else if (__instance._action != null && page.SelectedDevice!=null)
        {
            var bindings = __instance._action.bindings;
            int index = __instance._bindingIndex;
            if ((uint)index >= (uint)bindings.Count) return;
            var path=bindings[index].effectivePath;
            if(string.IsNullOrEmpty(path))return;
            if(device=="MidiDevice" && DrumLabel(path) is string hint)
            {
                label.text=page.SelectedActionMap?.name=="FourLaneDrums"?hint:
                    "MIDI "+int.Parse(path.AsSpan("<MidiDevice>/note".Length));
                return;
            }
            // Never replace an existing translation or a native icon with an
            // untranslated path. Use the connected control's friendly label.
            if(label.text?.StartsWith("Input.Control.",StringComparison.Ordinal)==true)
            {
                var control=InputControlPath.TryFindControl(page.SelectedDevice,path,0);
                if(!string.IsNullOrWhiteSpace(control?.displayName))label.text=control.displayName;
            }
        }
    }

    // General MIDI drum names are hints. Always keep the actual note number
    // visible. Nonstandard notes have no reliable instrument name.
    internal static string DrumLabel(string path)
    {
        const string prefix = "<MidiDevice>/note";
        if (path == null || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(path.AsSpan(prefix.Length), out int note)||(uint)note>127) return null;
        if(LocalizationManager.Language?.Code?.StartsWith("en",StringComparison.OrdinalIgnoreCase)!=true)
            return $"MIDI {note}";
        string name = note switch
        {
            35 or 36 => "Kick", 37 => "Side stick", 38 or 40 => "Snare", 39 => "Clap",
            41 or 43 => "Floor tom", 42 => "Closed hi-hat", 44 => "Pedal hi-hat",
            45 or 47 => "Low tom", 46 => "Open hi-hat", 48 or 50 => "High tom",
            49 or 57 => "Crash", 51 or 59 => "Ride", 52 => "China", 53 => "Ride bell",
            54 => "Tambourine", 55 => "Splash", 56 => "Cowbell",
            58 => "Vibraslap", 60 or 61 => "Bongo", 62 or 63 or 64 => "Conga",
            65 or 66 => "Timbale", 67 or 68 => "Agogo", 69 => "Cabasa", 70 => "Maracas",
            71 or 72 => "Whistle", 73 or 74 => "Guiro", 75 => "Claves", 76 or 77 => "Woodblock",
            78 or 79 => "Cuica", 80 or 81 => "Triangle", _ => null
        };
        return name == null ? $"MIDI {note}" : $"{name} ({note})";
    }
}
