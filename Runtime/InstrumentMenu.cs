using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Gilzoide.FlexUi;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Players;
using RebirthClient.Common.Input;
using RebirthClient.Menu.Calibration;
using RebirthCommon.Info;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;
using Input=UnityEngine.InputSystem.InputSystem;
using DeviceChangeEvent=Il2CppSystem.Action<UnityEngine.InputSystem.InputDevice,UnityEngine.InputSystem.InputDeviceChange>;

namespace TourKeys;

// Use the existing Settings viewport, nav group and native fields. The first
// two rows remain accessible by mouse and by submitting the Controls tab.
internal static partial class SettingsEntry
{
    const string ControlsHint="Choose your controls or adjust an instrument’s timing.";
    enum ScreenMode { Controls, Devices, Instrument, Edit, Match }
    static ScreenMode screen;
    static TMP_Text subtitle;
    static ButtonNavigatable configure, calibration;
    static HierarchicalNavGroup group;
    static PreviewLine summary;
    static Transform template;
    static readonly List<(ButtonNavigatable button,TMP_Text text)> options=new();
    static readonly List<Action> actions=new();
    static readonly List<(int slot,LocalPlayer player,InputDevice device,bool midi)> joined=new();
    static InputDevice selected;
    static DeviceChangeEvent changed;
    static int draft;
    static bool dirty=true,redraw,refocus;
    static string note;
    static int nextFocus;
    static UnityAction Click(Action a)=>DelegateSupport.ConvertDelegate<UnityAction>(a);

    static void InstallInstruments(Harmony patches)
    {
        InstallGuide(patches);
        changed=DelegateSupport.ConvertDelegate<DeviceChangeEvent>(
            new Action<InputDevice,InputDeviceChange>((device,change)=>{
                switch(change)
                {
                    case InputDeviceChange.Disconnected:
                    case InputDeviceChange.Removed:
                        InstrumentStore.Lost(device);
                        prompted.Remove(device.Pointer);
                        if(selected?.Pointer==device.Pointer)selected=null;
                        if(guidedDevice?.Pointer==device.Pointer)guideLost=true;
                        break;
                    case InputDeviceChange.ConfigurationChanged:
                    case InputDeviceChange.Added:
                    case InputDeviceChange.Reconnected:
                    case InputDeviceChange.Enabled:
                    case InputDeviceChange.Disabled:break;
                    default:return;
                }
                dirty=true;
            }));
        Input.add_onDeviceChange(changed);
        patches.Patch(AccessTools.DeclaredMethod(typeof(RebirthClient.Common.Input.InputManager),"SwapPlayerInputs"),
            postfix:new HarmonyMethod(typeof(SettingsEntry),nameof(Swapped)));
        InstallMatchPrompt(patches);
    }

    static void Swapped()=>dirty=true;

    internal static void TimingWarning(string message)
    {
        var dialogs=Object.FindObjectOfType<DialogManager>();
        if(!dialogs||dialogs.IsDialogOpen)return;
        dialogs.SpawnOneButtonDialog("Input Calibration",message,"OK",
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d=>d.Dismiss())));
    }

    static (ButtonNavigatable button,TMP_Text label) Option(string name,Action run)
    {
        var clone=Object.Instantiate(template,content,false);
        clone.name=name;
        var button=ButtonFor(clone,Click(()=>Guard(run)));
        var label=Label(clone.Find("Text"));
        label.richText=false;
        label.fontSizeMax=label.fontSize;
        label.fontSizeMin=17;
        label.enableAutoSizing=true;
        label.text=name;
        return (button,label);
    }

    static void SetupInstruments(Transform stock)
    {
        screen=ScreenMode.Controls;
        template=stock.Find("CalibrateButton");
        group=content.GetComponent<HierarchicalNavGroup>();
        calibration=Option("Instrument Calibration",OpenTiming).button;
        summary=new PreviewLine();
        summary.Root.name="Instrument details";
        summary.Root.gameObject.SetActive(false);
        group._onRed=new UnityEvent();
        group._onRed.AddListener(Click(()=>Guard(Back)));
        options.Clear();actions.Clear();
        dirty=true;
    }

    static void ResetInstruments()
    {
        StopMatching();
        options.Clear();actions.Clear();joined.Clear();
        selected=null;guidedDevice=null;resumeTiming=false;
        screen=ScreenMode.Controls;
        summary=null;template=null;group=null;calibration=null;configure=null;
        subtitle=null;
    }

    static void Guard(Action a)
    {
        try { a(); }
        catch(Exception error)
        {
            Debug.LogWarning("Rebinding: instrument menu. "+error);
            if(settings && settings.isActiveAndEnabled && !settings._dialogManager.IsDialogOpen)
            {
                var reason=error is ArgumentException or InvalidOperationException ? error.Message :
                    "Check the instrument is connected and try again.";
                settings._dialogManager.SpawnOneButtonDialog("Instrument Calibration",reason,"OK",
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d=>d.Dismiss())));
            }
        }
    }

    static bool Ready()=>settings && settings.isActiveAndEnabled && settings._page.IsCurrentPage &&
        !settings._page.PageManager.Transitioning && !settings._dialogManager.IsDialogOpen;
    static void FocusControls()
    {
        if(!Ready())return;
        ShowPreview();
        if(!preview.activeInHierarchy)return;
        if(screen!=ScreenMode.Controls) CloseInstruments();
        RefreshPlayers();
        Focus(configure);
    }

    static void Focus(ButtonNavigatable first)
    {
        group.SetHierarchyDirty();
        content.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
        group.SelectNavigatable(first,true,SelectionOrigin.Programmatically);
    }

    static void CloseInstruments()
    {
        StopMatching();
        screen=ScreenMode.Controls;
        redraw=refocus=false;
        note=null;
        if(!calibration)return;
        foreach(var o in options)if(o.button)o.button.gameObject.SetActive(false);
        actions.Clear();
        if(summary?.Root)summary.Root.gameObject.SetActive(false);
        configure.gameObject.SetActive(true);
        calibration.gameObject.SetActive(true);
        title.text=tabText.text;
        subtitle.text=ControlsHint;
    }

    static void Back()
    {
        settings._page.PlayBackSound();
        if(screen==ScreenMode.Controls){ sidebar.Focus();return; }
        if(screen==ScreenMode.Edit){Show(ScreenMode.Instrument,1);return;}
        if(screen==ScreenMode.Match && wanted!=null){Show(ScreenMode.Match);return;}
        if(screen==ScreenMode.Match && joined.Count>1){Show(ScreenMode.Devices);return;}
        if(screen==ScreenMode.Instrument && joined.Count>1){Show(ScreenMode.Devices);return;}
        CloseInstruments();
        RefreshPlayers();
        Focus(calibration);
    }

    static void RefreshJoined()
    {
        joined.Clear();
        var slots=GlobalVariables.Players?._players;
        var input=GlobalVariables.Input;
        for(int i=0;i<Math.Min(slots?.Length??0,input?._playerInputs?.Length??0);++i)
        {
            var player=slots[i]?.TryCast<LocalPlayer>();
            if(player?.Profile==null||player.Profile.IsBot) continue;
            void Add(InputDevice device,bool midi)
            {
                if(device is {added:true}&&InstrumentStore.Known(device))
                    joined.Add((i,player,device,midi));
            }
            Add(input.GetPlayerMainDevice(i),false);
            if(input.HasMidiPairing(i))Add(input.GetPlayerMidiDevice(i),true);
        }
    }

    static void OpenTiming()
    {
        if(!Ready())return;
        InstrumentStore.Refresh();
        RefreshJoined();
        selected=joined.Count==1?joined[0].device:null;
        if(selected==null)Show(ScreenMode.Devices);
        else Choose(selected);
    }

    static void Choose(InputDevice device)
    {
        selected=device;
        Show(InstrumentStore.Candidates(device).Length==0?ScreenMode.Instrument:ScreenMode.Match);
    }

    static void Show(ScreenMode target,int index=0,string message=null)
    {
        StopMatching();
        screen=target;
        note=message;
        nextFocus=index;
        redraw=refocus=true;
    }

    static void AddOption(string label,Action act)
    {
        int index=actions.Count;
        if(index==options.Count)
        {
            var o=Option("Instrument action "+index,()=>{
                if(redraw || index>=actions.Count || !Ready() || MatchedThisFrame())return;
                if(wanted==null || index==actions.Count-1)actions[index]();
            });
            options.Add(o);
        }
        actions.Add(act);
        var item=options[index];
        item.text.text=label;
        item.button.gameObject.SetActive(true);
    }

    static void Draw()
    {
        redraw=false;
        RefreshJoined();
        var target=joined.FirstOrDefault(p=>p.device.Pointer==selected?.Pointer);
        if(target.device==null && screen!=ScreenMode.Devices)
        {
            StopMatching();
            selected=null;screen=ScreenMode.Devices;note="Choose a connected instrument.";
        }
        if(target.device!=null && screen is ScreenMode.Instrument or ScreenMode.Edit &&
            InstrumentStore.Candidates(selected).Length!=0)screen=ScreenMode.Match;
        foreach(var row in rows)row.Root.gameObject.SetActive(false);
        var hero=preview.transform.Find("Viewport/Player Instrument");
        if(hero)hero.GetComponent<UnityEngine.UI.Image>().enabled=false;
        actions.Clear();
        title.text="Instrument Calibration";
        summary.Root.gameObject.SetActive(false);
        string hint;
        if(screen==ScreenMode.Devices)
        {
            hint=joined.Count==0?"Join with an instrument to set its timing.":"Choose an instrument. Its timing follows it between players.";
            foreach(var item in joined)
            {
                var d=item.device;
                string value=InstrumentStore.NeedsMatch(d)?"Match instrument":
                    InstrumentStore.Offset(d) is int ms?ms+" ms":"Player timing";
                AddOption($"P{item.slot+1}     {InstrumentStore.Name(d)}     ·     {value}",()=>Choose(d));
            }
            if(joined.Count==0)AddOption("Back to Controls",Back);
        }
        else if(screen==ScreenMode.Match)
        {
            hint=wanted!=null?"Press a fret, pad or button on "+wanted+". Back cancels.":
                "Choose a saved name, then press a button on that instrument.";
            foreach(var name in InstrumentStore.Candidates(selected))
                AddOption(name,()=>BeginMatch(name));
            AddOption(InstrumentStore.NeedsMatch(selected)?"Skip and use player timing":"Back",()=>{StopMatching();Back();});
        }
        else
        {
            string name=InstrumentStore.Name(selected);
            int? saved=InstrumentStore.Offset(selected);
            int native=CalibrationSync.PlayerTiming(target.player);
            int current=saved??native;
            bool edit=screen==ScreenMode.Edit;
            var instrument=target.midi?Instrument.FourLaneDrums:target.player.Profile.Instrument;
            summary.Show(name,(edit?draft:current)+" ms",target.midi?"MIDI drums":selected.displayName??"Player "+(target.slot+1),
                slot:target.slot,emblem:ControlsArt.InstrumentBadge(instrument),
                caption:edit?"New timing":saved.HasValue?"Instrument timing":"Player timing");
            if(edit)
            {
                hint="Save this timing for everyone who uses this instrument.";
                AddOption("Increase by 1 ms",()=>Nudge(1));
                AddOption("Decrease by 1 ms",()=>Nudge(-1));
                AddOption("Enter a number",()=>TextEntry(false));
                AddOption("Save timing",()=>SaveOffset(draft));
                AddOption("Cancel",Back);
            }
            else
            {
                hint=saved.HasValue?"Anyone playing this instrument uses its saved timing.":"Calibrate once to save the timing for all players, including guests.";
                AddOption("Calibrate instrument",BeginGuide);
                AddOption("Adjust timing manually",()=>{draft=current;Show(ScreenMode.Edit);});
                AddOption("Rename instrument",()=>TextEntry(true));
                if(saved.HasValue)AddOption("Use player timing",ConfirmReset);
                if(joined.Count>1)AddOption("Change instrument",()=>Show(ScreenMode.Devices));
                var picture=ControlsArt.Picture(preview.transform.Find("Viewport"),"Player Instrument",ControlsArt.DeviceArt(selected));
                picture.rectTransform.anchorMin=new Vector2(.56f,.065f);
                picture.rectTransform.anchorMax=new Vector2(.96f,.397f);
                picture.rectTransform.offsetMin=picture.rectTransform.offsetMax=Vector2.zero;
            }
        }
        subtitle.text=note??hint;
        for(int i=actions.Count;i<options.Count;i++)options[i].button.gameObject.SetActive(false);
        if(actions.Count!=0 && refocus)Focus(options[Math.Clamp(nextFocus,0,actions.Count-1)].button);
        configure.gameObject.SetActive(false);calibration.gameObject.SetActive(false);
        group.SetHierarchyDirty();
        content.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
        if(actions.Count!=0 && refocus)Focus(options[Math.Clamp(nextFocus,0,actions.Count-1)].button);
        refocus=false;
    }

    static void Nudge(int delta)
    {
        draft=Math.Clamp(draft+delta,0,999);
        redraw=true;
    }

    static bool Current(InputDevice device)
    {
        if(device==null || selected?.Pointer!=device.Pointer || !device.added || !device.enabled ||
            !preview||!preview.activeInHierarchy||screen==ScreenMode.Controls)return false;
        RefreshJoined();
        return joined.Any(x=>x.device.Pointer==device.Pointer)&& InstrumentStore.Candidates(device).Length==0;
    }

    static void SaveOffset(int? value)
    {
        if(!Current(selected))throw new InvalidOperationException("Reconnect the instrument and try again.");
        InstrumentStore.SetOffset(selected,value);
        CalibrationSync.Changed();
        Show(ScreenMode.Instrument,0,value.HasValue?"Timing saved for all players.":"Using each player’s original timing.");
    }

    static void ConfirmReset()
    {
        var d=selected;
        Il2CppSystem.Action<Dialog> Choice(bool reset)=>
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(dialog=>{
                dialog.Dismiss();
                if(reset&&Current(d))Guard(()=>SaveOffset(null));
            }));
        settings._dialogManager.SpawnTwoButtonDialog("Use player timing",
            "Remove the saved timing for "+InstrumentStore.Name(d)+"? Its name and bindings will stay the same.",
            "Use player timing",Choice(true),"Cancel",Choice(false));
    }

    static void TextEntry(bool rename)
    {
        var d=selected;
        Il2CppSystem.Action<TextEntryDialog> Choice(bool accept)=>
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<TextEntryDialog>>((Action<TextEntryDialog>)(dialog=>{
                string text=dialog.InputField.text?.Trim();
                dialog.Dismiss();
                if(!accept||!Current(d))return;
                Guard(()=>{
                    if(rename)
                    {
                        InstrumentStore.Rename(d,text);
                        CalibrationSync.Changed();
                        Show(ScreenMode.Instrument,2,"Name saved. Your timing is unchanged.");
                    }
                    else
                    {
                        if(!int.TryParse(text,out int ms)||ms<0||ms>999)throw new ArgumentException("Enter a whole number from 0 to 999.");
                        draft=ms;Show(ScreenMode.Edit,3);
                    }
                });
            }));
        var prompt=settings._dialogManager.SpawnTextEntryDialog(rename?"Rename instrument":"Adjust timing",
            rename?"Give this instrument a name you’ll recognise.":"Enter a timing from 0 to 999 milliseconds.",
            rename?"Instrument name":"Milliseconds",rename?"Save name":"Set timing",Choice(true),"Cancel",Choice(false));
        prompt.InputField.characterLimit=rename?32:3;
        prompt.InputField.text=rename?InstrumentStore.Name(d):draft.ToString();
        prompt.InputField.Select();
    }

    internal static void TickInstruments()
    {
        try
        {
            if(dirty)
            {
                dirty=false;
                InstrumentStore.Refresh();
                CalibrationSync.Changed();
                if(mainMenu && mainMenu.isActiveAndEnabled)SchedulePrompt(mainMenu);
                if(preview&&preview.activeInHierarchy)UpdatePlayers();
            }
            if(promptPending||openMatch!=null)TickPrompt();
            if(guidedDevice!=null)TickGuide();
            if(screen!=ScreenMode.Controls && preview && preview.activeInHierarchy && Ready())
            {
                if(redraw)Draw();
                if(screen==ScreenMode.Match)PollMatch();
            }
        }
        catch(Exception e)
        {
            if(preview && preview.activeInHierarchy)CloseInstruments();
            guidedDevice=null;
            Debug.LogWarning("Rebinding: instrument calibration unavailable. "+e);
        }
    }
}
