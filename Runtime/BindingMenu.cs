using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BepInEx.Logging;
using HarmonyLib;
using RebirthClient.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using static TourKeys.Names;

namespace TourKeys;

internal static class BindingMenu
{
    internal sealed class Row
    {
        public string Label, Detail;
        public Action Action;
        public bool Checked;
    }
    enum Page { Home, Scheme, Mode, Actions, Binding, Slot, Manual, Presets, Manage, Profiles, Verify, Listening }
    static ManualLogSource log;
    static NativeBindingView view;
    static readonly List<Row> rows=new();
    static readonly Stack<(Page page,int focus,int first)> parents=new();
    static Page page;
    static bool pendingOpen, takeFocus, dirty, redraw;
    static int focus, first, slot, attempts, seconds;
    static float nextTry, expiry;
    static string map,key,banner,confirmTitle,confirmText;
    static Action queued,accepted;
    static Action<string> receive;
    static Scheme scheme;
    static Layouts layouts;
    static bool Capturing=>receive!=null;
    static string Context=>scheme+"  /  "+Group(map);
    internal static void Install(Harmony patches,ManualLogSource logger)
    {
        log=logger;
        SettingsEntry.Install(patches,Open,()=>view!=null,Move,Enter,Return,Close,()=>Capturing,()=>page!=Page.Home,Horizontal);
    }
    static void Open(bool focusPane)
    {
        pendingOpen=true;
        takeFocus|=focusPane;
        nextTry=0;
        if(attempts>=10) attempts=0;
    }
    internal static void Close()
    {
        pendingOpen=takeFocus=false;
        queued=null;
        parents.Clear();
        EndListen();
        if(view==null) return;
        var old=view;
        view=null;
        SettingsEntry.HideBindingPane(old.Root);
        old.Dispose();
    }
    static void Init()
    {
        if(Time.realtimeSinceStartup<nextTry || attempts>=10) return;
        nextTry=Time.realtimeSinceStartup+1f;
        if(!Storage.InMenu() || GlobalVariables.Input?.DefaultActions?.Asset==null ||
            GlobalVariables.Input._defaultBindings?.Schemes==null) return;
        try
        {
            var data=Engine.Load();
            if(data.Schemes.Length==0) return;
            layouts=data;
            Select(data.Schemes[0]);
            log.LogInfo($"Loaded {data.Schemes.Length} schemes, {data.Schemes.Sum(s=>s.Rows.Count)} controls.");
            if(Storage.Exists())
            {
                try
                {
                    data.Import(Storage.Read());
                    int n=data.Pending;
                    Engine.Apply(data);
                    foreach(var s in data.Schemes) s.Accept();
                    log.LogInfo($"Restored {n} saved controls.");
                }
                catch(Exception ex)
                {
                    foreach(var s in data.Schemes) s.Rows=Scheme.Copy(s.Saved);
                    banner="Saved controls could not load. Original bindings are active.";
                    log.LogError(ex);
                }
            }
        }
        catch(Exception ex)
        {
            if(++attempts==1 || attempts==10) log.LogWarning(ex);
        }
    }
    internal static void Tick()
    {
        try
        {
            if(layouts==null) { Init(); if(layouts==null) return; }
            if(view==null && !pendingOpen) return;
            if(!SettingsEntry.IsSettingsScreenOpen || !Storage.InMenu()) { Close(); return; }
            if(pendingOpen)
            {
                pendingOpen=false;
                if(view==null)
                {
                    view=new NativeBindingView(i=>Queue(i+first),Scroll);
                    Root(banner);
                }
                SettingsEntry.ShowBindingPane(view.Root,takeFocus);
                takeFocus=false;
            }
            if(!view.Root || !view.Root.activeInHierarchy) { Close(); return; }
            if(Capturing) PollCapture();
            else if(!SettingsEntry.HandlesCurrentPageInput)
            {
                var k=Keyboard.current; var pad=Gamepad.current;
                if(k?.upArrowKey.wasPressedThisFrame==true||pad?.dpad.up.wasPressedThisFrame==true) Move(-1);
                if(k?.downArrowKey.wasPressedThisFrame==true||pad?.dpad.down.wasPressedThisFrame==true) Move(1);
                if(k?.enterKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true) Enter();
                if(k?.escapeKey.wasPressedThisFrame==true||pad?.buttonEast.wasPressedThisFrame==true) Return();
            }
            var action=queued;
            queued=null;
            if(action!=null)
            {
                try { action(); }
                catch(Exception ex)
                {
                    log.LogWarning(ex);
                    if(Capturing) { EndListen(); Up(); }
                    Message(ex.Message);
                }
            }
            if(view==null) return;
            if(dirty) Build();
            if(redraw) { redraw=false; view.UpdateRows(rows,focus,first); }
        }
        catch(Exception error)
        {
            log.LogError(error);
            Close();
        }
    }
    static void Message(string text) { banner=text; dirty=true; }
    static void Select(Scheme s)
    {
        scheme=s;
        if(!scheme.Maps.Contains(map)) map=scheme.Maps.First();
    }
    static void Root(string note=null)
    {
        parents.Clear();
        page=Page.Home;
        first=focus=0;
        Message(note);
    }
    static void Down(Page next,int index=0)
    {
        parents.Push((page,focus,first));
        page=next; first=0; focus=Math.Max(0,index);
        Message(null);
    }
    static void Up(string note=null)
    {
        if(parents.Count==0) { SettingsEntry.ReturnToBindingTab();return; }
        (page,focus,first)=parents.Pop();
        Message(note);
    }
    static void Move(int delta)
    {
        if(view==null || Capturing || rows.Count==0) return;
        focus=Math.Clamp(focus+delta,0,rows.Count-1);
        Visible();
    }
    static void Visible()
    {
        int last=Math.Max(0,rows.Count-view.Capacity);
        focus=Math.Clamp(focus,0,Math.Max(0,rows.Count-1));
        first=Math.Clamp(first,0,last);
        if(focus<first) first=focus;
        if(focus>=first+view.Capacity) first=focus-view.Capacity+1;
        redraw=true;
    }
    static void Scroll(int index)
    {
        if(view==null || rows.Count==0 || Capturing) return;
        first=Math.Clamp(index,0,Math.Max(0,rows.Count-view.Capacity));
        focus=Math.Clamp(focus,first,Math.Min(rows.Count-1,first+view.Capacity-1));
        redraw=true;
    }
    static void Horizontal(int delta)
    {
        if(page==Page.Home && focus==0)
        {
            var a=layouts.Schemes;
            Select(a[(Array.IndexOf(a,scheme)+a.Length+delta)%a.Length]);
            Message(null);
        }
        else if(page==Page.Home && focus==1)
        {
            var a=scheme.Maps.ToArray();
            map=a[(Array.IndexOf(a,map)+a.Length+delta)%a.Length]; Message(null);
        }
        else if(delta<0) Return();
        else Enter();
    }
    static void Enter()=>Queue(focus);
    static void Return() { if(!Capturing) queued=()=>Up(); }
    static void Queue(int i)
    {
        if(view==null || (uint)i>=(uint)rows.Count || dirty) return;
        focus=i;
        queued=rows[i].Action;
        redraw=true;
    }
    static void Add(string label,Action click,string description="",bool selected=false)
        =>rows.Add(new Row{Label=label,Action=click,Detail=description,Checked=selected});
    static void BackRow()=>Add("Back",()=>Up());
    static void Ask(string title,string description,Action action)
    {
        confirmTitle=title; confirmText=description; accepted=action;
        Down(Page.Verify);
    }
    static void Save()
    {
        void Commit()
        {
            Storage.Save(layouts);
            Root("Controls applied and saved.");
        }
        var warnings=layouts.Conflicts().ToList();
        if(warnings.Count==0) Commit();
        else Ask("Apply shared inputs?",warnings[0].Replace('\n',' ')+(warnings.Count>1?"  (+"+(warnings.Count-1)+")":""),Commit);
    }
    static void ApplyRow()
    {
        int n=layouts.Pending;
        Add("Apply changes",n==0?null:Save,n==0?"No pending changes":(n==1?"1 change":n+" changes")+" across all schemes");
    }
    static string Short(string value,int limit=84)=>value?.Length>limit?value.Substring(0,limit-3)+"...":value;
    static string Describe(string action)
    {
        string text=Join(scheme.Rows[action]);
        return Short(text,76);
    }
    static void Build()
    {
        dirty=false; rows.Clear();
        string title="CONTROLS",caption=Context,help=null,detail=null;
        int n=layouts.Pending;
        string[] inputs=key==null || !scheme.Rows.ContainsKey(key)?Array.Empty<string>():scheme.Rows[key];
        switch(page)
        {
            case Page.Home:
                caption="Customise the controls for each instrument and game mode.";
                help="Select the scheme you use in your player profile.";
                detail=n==0?"Bindings are shared by players using the same scheme.":"Choose Apply changes to save your edits.";
                Add("Control scheme",()=>Down(Page.Scheme,Array.IndexOf(layouts.Schemes,scheme)),scheme.ToString());
                Add("Game mode",()=>Down(Page.Mode,Array.IndexOf(scheme.Maps.ToArray(),map)),Group(map));
                Add("Edit bindings",()=>Down(Page.Actions),scheme.Keys(map).Count()+" actions");
                Add("Presets",()=>Down(Page.Presets),"Preview a layout before applying it");
                var keys=Preset.MainKeys(scheme,map);
                if(keys.Length>0) Add("Bind in order",()=>Sequence(keys),"Assign "+keys.Length+" controls in sequence");
                Add("Manage layouts",()=>Down(Page.Manage),"Profiles, resets and shared inputs");
                ApplyRow();
                break;
            case Page.Scheme:
                title="CONTROL SCHEME";caption="Choose a layout to edit.";
                help="Use the same scheme in your player profile to play with these bindings.";
                foreach(var s in layouts.Schemes) Add(s.ToString(),()=>{Select(s); Up();},
                    s.Pending>0?"Pending changes":s.Custom?"Custom layout":"Original layout",s==scheme);
                BackRow(); break;
            case Page.Mode:
                title="GAME MODE";caption=scheme.ToString();
                help="Each mode has its own bindings. Menu controls are edited separately.";
                foreach(var m in scheme.Maps) Add(Group(m),()=>{map=m; Up();},scheme.Keys(m).Count()+" actions",m==map);
                BackRow(); break;
            case Page.Actions:
                title="EDIT BINDINGS";
                help="Choose an action to replace an input or add an alternate.";
                detail=scheme.Conflicts(map).FirstOrDefault()??"Use Back to return to Controls.";
                foreach(var k in scheme.Keys(map))
                    Add(Names.Action(k),()=>{key=k;Down(Page.Binding);},Describe(k),!scheme.Rows[k].SequenceEqual(scheme.Saved[k]));
                ApplyRow();BackRow();break;
            case Page.Binding:
                title=Names.Action(key).ToUpperInvariant();
                help="Choose an assigned input below to change or remove it.";
                detail="Original   "+Short(Join(scheme.Original[key]),70);
                Add("Listen for input",()=>StartCapture(v=>Assign(v,-2),Names.Action(key)),"Replace all inputs for this action");
                Add("Choose manually",()=>{slot=-2;Down(Page.Manual);},"Replace all inputs from a list");
                Add("Add alternate",()=>{slot=-1;Down(Page.Slot);},"Keep the current inputs");
                if(Scheme.Optional(key) && inputs.Length>0)
                    Add("Unassign",()=>{scheme.Set(key);Up("Input removed.");});
                Add("Reset action",()=>{scheme.Set(key,scheme.Original[key]);Up("Original input restored.");});
                for(int i=0;i<inputs.Length;i++)
                {
                    int index=i;
                    Add(Input(inputs[i]),()=>{slot=index;Down(Page.Slot);},"Assigned input "+(i+1));
                }
                BackRow();break;
            case Page.Slot:
                title=slot<0?"ADD ALTERNATE":"CHANGE INPUT";
                caption=Names.Action(key);
                help=slot<0?"Add another way to trigger this action.":"Current input   "+Input(inputs[slot]);
                Add("Listen for input",()=>StartCapture(v=>Assign(v,slot),Names.Action(key)));
                Add("Choose manually",()=>Down(Page.Manual,slot<0?0:Array.IndexOf(scheme.Choices,inputs[slot])));
                if(slot>=0 && (inputs.Length>1||Scheme.Optional(key))) Add("Remove this input",()=>{
                    scheme.Set(key,inputs.Where((_,i)=>i!=slot).ToArray());Up("Input removed.");});
                BackRow();break;
            case Page.Manual:
                title="CHOOSE INPUT"; caption=Names.Action(key)+"  /  "+scheme;
                help=slot<0?(slot==-2?"Replace all assigned inputs.":"Add another input."):"Replace "+Input(inputs[slot])+".";
                foreach(var input in scheme.Choices) Add(Input(input),()=>Assign(input,slot),"",inputs.Contains(input));
                BackRow(); break;
            case Page.Presets:
                title="PRESETS";
                help="Choose a preset to review. Your changes take effect when you apply them.";
                foreach(var preset in Preset.For(scheme,map))
                    Add(preset.ToString(),()=>{preset.Use(); Up(); Down(Page.Actions); Message("Preview   "+preset);});
                BackRow();break;
            case Page.Manage:
                title="MANAGE LAYOUTS";help="Profiles include every scheme. Loading a profile previews it first.";
                Add("Layout profiles",()=>Down(Page.Profiles),"Save or load up to three layouts");
                Add("Discard pending changes",n==0?null:()=>Ask("Discard all pending changes?","Your last applied controls will stay active.",()=>{
                    foreach(var s in layouts.Schemes)s.Rows=Scheme.Copy(s.Saved);Root("Pending changes discarded.");}));
                Add("Reset this mode",()=>{foreach(var k in scheme.Keys(map).ToArray())scheme.Set(k,scheme.Original[k]); Root("Mode reset. Apply to save.");},Context);
                Add("Reset all controls",()=>Ask("Reset all controls?","All schemes will return to their original inputs. Saved profiles will remain.",()=>{
                    foreach(var s in layouts.Schemes)s.Rows=Scheme.Copy(s.Original);
                    Storage.Save(layouts);Root("Original controls restored.");}));
                BackRow();
                foreach(var warning in layouts.Conflicts())
                {
                    var parts=warning.Split('\n');
                    Add(parts[0],null,parts.Last());
                }
                break;
            case Page.Profiles:
                title="LAYOUT PROFILES";caption="Save the current preview or load a full set of controls.";
                help="A profile contains the layouts of every instrument and mode.";
                for(int i=1;i<=3;i++)
                {
                    string id="Layout"+i, label="Profile "+i;
                    bool exists=Storage.Exists(id);
                    void Store() { Storage.Save(layouts,id);if(page==Page.Verify)Up();Message(label+" saved."); }
                    Add("Save to "+label,()=>{if(exists)Ask("Replace "+label+"?","The stored layout will be overwritten.",Store);else Store();},exists?"Saved":"Empty");
                    Add("Load "+label,exists?()=>Ask("Load "+label+"?","This replaces all pending edits with the stored layout.",()=>{
                        layouts.Import(Storage.Read(id));Root(label+" loaded. Apply to save.");}):null);
                }
                BackRow();break;
            case Page.Verify:
                title="CONFIRM";caption=confirmTitle;help=confirmText;
                Add("Cancel",()=>Up());Add("Confirm",accepted);break;
            case Page.Listening:
                title="LISTENING";caption=Context;
                help="Press a key, hit a pad or move a control on the selected device.";
                detail="Esc cancels. Choose Esc manually to assign it.";
                Add("Cancel",CancelCapture,"Waiting for "+captureLabel+"   ("+seconds+"s)");
                break;
        }
        int count=layouts.Conflicts().Count();
        if(count>0 && page==Page.Home) detail=count+" shared inputs. Review them in Manage layouts.";
        view.SetPage(title,caption,Short(banner??help??"",155),Short(detail??""));
        Visible();
    }
    static void Assign(string value,int index)
    {
        var paths=scheme.Rows[key].ToList();
        if(index==-2) paths.Clear();
        if(index<0) paths.Add(value); else paths[index]=value;
        scheme.Set(key,paths.ToArray());
        while(page!=Page.Actions && parents.Count>0) Up();
        Message(scheme.Conflicts(map).FirstOrDefault()??Names.Action(key)+"   "+Describe(key));
    }
    static string captureLabel;
    static void StartCapture(Action<string> fn,string label)
    {
        Listen.Begin(scheme);
        captureLabel=label; receive=fn;
        expiry=Time.realtimeSinceStartup+12f;
        seconds=12;
        Down(Page.Listening);
        SettingsEntry.SetCaptureLock(true);
    }
    static void EndListen()
    {
        if(!Capturing) return;
        receive=null;
        Listen.Stop();
        SettingsEntry.SetCaptureLock(false);
    }
    static void CancelCapture() { EndListen();Up("Input capture cancelled."); }
    static void PollCapture()
    {
        if(Time.realtimeSinceStartup>expiry || Keyboard.current?.escapeKey.wasPressedThisFrame==true)
        { CancelCapture();queued=null;return; }
        var next=(int)Math.Ceiling(expiry-Time.realtimeSinceStartup);
        if(next!=seconds) {seconds=next;dirty=true;}
        if(queued!=null) return;
        string path=Listen.Poll();
        if(path==null) return;
        var callback=receive;
        EndListen();Up();
        queued=()=>callback(path);
    }
    static void Sequence(string[] keys)
    {
        var values=new List<string>();
        void Step()
        {
            if(values.Count==keys.Length)
            {
                Preset.Assign(scheme,map,values.ToArray());
                Down(Page.Actions);
                Message("Sequence ready. Review the bindings before applying.");
                return;
            }
            StartCapture(value=>{
                if(!values.Contains(value)) {values.Add(value);Step();}
                else {Step();Message("Already assigned. Choose a different input.");}
            },(values.Count+1)+"/"+keys.Length+"   "+Names.Action(keys[values.Count]));
        }
        Ask("Bind in order?","Replace inputs for these "+keys.Length+" actions, including alternates. Cancel at any step to keep them.",()=>{Up();Step();});
    }
}
