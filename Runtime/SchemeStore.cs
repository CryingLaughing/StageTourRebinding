using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BepInEx;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Input.Actions;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Menu.Bindings;
using UnityEngine;
using UnityEngine.InputSystem;
using Manager=RebirthClient.Common.Input.InputManager;

namespace TourKeys;

// The editor writes to DefaultActions. Stage Tour creates each player from a
// separate registry. Persist only the edited schemes, and rebuild that registry
// before the first player can join.
internal static class SchemeStore
{
    static readonly ProfileFile<Scheme[]> file=new(Path.Combine(Paths.ConfigPath,"StageTourRebinding","Schemes.json"));
    static Scheme[] previous=Array.Empty<Scheme>();
    static readonly Dictionary<string,string> original=new(StringComparer.OrdinalIgnoreCase);
    internal static string Original(string group) => original.GetValueOrDefault(group);
    // Keyed by concrete layout or a hashed hardware identity. Never persist
    // slot numbers, device indexes, nicknames or raw serial numbers.
    static readonly Dictionary<string,string> defaults=new(StringComparer.Ordinal);
    internal static string Layout(InputDevice device)=>"layout:"+device.layout;
    internal static bool IsDefault(string key,string group)=>key!=null&&defaults.GetValueOrDefault(key)==group;

    internal static void ToggleDefault(string key,string group)
    {
        if(key==null||!Scheme.Custom(group)||failed)return;
        if(IsDefault(key,group))defaults.Remove(key);
        else defaults[key]=group;
    }

    static void IndexDefaults(Scheme[] records)
    {
        defaults.Clear();
        foreach(var s in records)
            foreach(var key in s.DefaultFor??Array.Empty<string>())
                if(!string.IsNullOrWhiteSpace(key)&&key.Length<=256)defaults.TryAdd(key,s.Group);
    }

    static string Preferred(InputDevice device,Func<string,bool> supports)
    {
        if(defaults.Count==0)return null;
        string key=InstrumentIdentity.UniqueDevice(device);
        if(key!=null&&defaults.TryGetValue(key,out var exact)&&supports(exact))return exact;
        return defaults.TryGetValue(Layout(device),out var general)&&supports(general)?general:null;
    }

    static IntPtr owner;
    static bool pending,failed;
    static string last="[]";
    static readonly Dictionary<int,(InputDevice device,string group)> choices=new();
    static readonly HashSet<int> recallMain=new(),recallMidi=new();
    // IL2CPP boxes Nullable<T> as the value itself or null. Reading the
    // Nullable<T>.Value wrapper here can shift the string fields by one.
    internal static InputControlScheme Selected(BindingsPage page)
    {
        var boxed=page.SelectedControlScheme;
        if(boxed is null)return null;
        var typed=boxed.TryCast<InputControlScheme>();
        if(typed is not null)return typed;
        return boxed.HasValue?boxed.Value:null;
    }
    static DialogManager dialogs;
    static string notice;
    static int notifyBy;

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(BindingsPage),"OnDisable"),prefix:new HarmonyMethod(typeof(SchemeStore),nameof(Leave)));
        h.Patch(AccessTools.Method(typeof(PlayerActions),"CopyControlScheme"),postfix:new HarmonyMethod(typeof(SchemeStore),nameof(Copied)));
        h.Patch(AccessTools.Method(typeof(PlayerActions),"AddControlScheme"),prefix:new HarmonyMethod(typeof(SchemeStore),nameof(DevicePath)));
        h.Patch(AccessTools.Method(typeof(BindingsPage),"SetInputDevice"),
            prefix:new HarmonyMethod(typeof(SchemeStore),nameof(Remember)),
            postfix:new HarmonyMethod(typeof(SchemeStore),nameof(ShowActive)));
        // Automatic detection can select the first compatible preset as the
        // prompt closes. Restore the player's choice after that step too.
        h.Patch(AccessTools.Method(typeof(BindingsPage),"DevicePromptFinished"),
            postfix:new HarmonyMethod(typeof(SchemeStore),nameof(ShowActive)));
        h.Patch(AccessTools.Method(typeof(Manager),"RegisterPlayer"),postfix:new HarmonyMethod(typeof(SchemeStore),nameof(Registered)));
        h.Patch(AccessTools.Method(typeof(Manager),"JoinPlayer"),postfix:new HarmonyMethod(typeof(SchemeStore),nameof(Joined)));
        h.Patch(AccessTools.Method(typeof(Manager),"OnPlayerProfileChange"),postfix:new HarmonyMethod(typeof(SchemeStore),nameof(ProfileChanged)));
        foreach(var method in new[] {
            AccessTools.Method(typeof(Manager),"SetMidiPairing",new[]{typeof(int),typeof(Minis.MidiDevice),typeof(bool)}),
            AccessTools.Method(typeof(Manager),"SetMidiPairing",new[]{typeof(int),typeof(Minis.MidiDevice)}),
            AccessTools.Method(typeof(Manager),"RemoveMidiPairing") })
            h.Patch(method,prefix:new HarmonyMethod(typeof(SchemeStore),nameof(BeforePairing)),
                postfix:new HarmonyMethod(typeof(SchemeStore),nameof(AfterPairing)));
    }

    // A join may be reported more than once. Never replay a different slot's
    // profile just because someone else joined or connected a drum kit.
    static void Registered(int __0)
    {
        if(__0<0)return;
        recallMain.Add(__0);
        recallMidi.Add(__0);
    }

    static void ProfileChanged(int __1)=>Registered(__1);

    static void Joined(Manager __instance,InputDevice __0)
    {
        if(__0==null)return;
        for(int i=0;i<(__instance._playerInputs?.Length??0);i++)
            if(__instance._playerInputs[i]?.Item1?._actions?.CurrentDevice?.Pointer==__0.Pointer)
                Registered(i);
    }

    // Pairing a MIDI kit can recreate the main actions too. Guests have no
    // saved preferences, so preserve the live selection across the native call.
    sealed class Primary
    {
        internal IntPtr profile,device;
        internal string token;
    }

    static void BeforePairing(Manager __instance,int __0,out Primary __state)
    {
        __state=null;
        try
        {
            var players=GlobalVariables.Players?._players;
            if(__0<0||__0>=Math.Min(players?.Length??0,__instance._playerInputs?.Length??0))return;
            var profile=players[__0]?.Profile;
            if(profile==null||profile.IsBot)return;
            var device=__instance.GetPlayerMainDevice(__0);
            if(device==null||!device.added)return;
            string token=__instance.GetPlayerInputScheme(__0);
            if(!string.IsNullOrEmpty(token))
                __state=new Primary { profile=profile.Pointer,device=device.Pointer,token=token };
        }
        catch(Exception e){Debug.LogWarning("Rebinding: could not read the primary scheme. "+e.Message);}
    }

    static void AfterPairing(Manager __instance,int __0,Primary __state)
    {
        if(__0>=0)recallMidi.Add(__0);
        if(__state==null)return;
        try
        {
            var players=GlobalVariables.Players?._players;
            if(__0>=Math.Min(players?.Length??0,__instance._playerInputs?.Length??0)||
                players[__0]?.Profile?.Pointer!=__state.profile||
                __instance.GetPlayerMainDevice(__0)?.Pointer!=__state.device)return;
            string current=__instance.GetPlayerInputScheme(__0);
            if(current==__state.token)return;
            var actions=__instance._playerInputs[__0]?.Item1?._actions;
            if(!string.IsNullOrEmpty(current)&&current!=actions?.DefaultScheme)return;
            if(__instance.GetPlayerSupportedInputSchemes(__0)?.Any(s=>s==__state.token)==true)
                __instance.SetPlayerInputScheme(__0,__state.token);
        }
        catch(Exception e){Debug.LogWarning("Rebinding: could not restore the primary scheme. "+e.Message);}
    }

    static void Recall(Manager manager)
    {
        var players=GlobalVariables.Players?._players;
        int count=Math.Min(players?.Length??0,manager._playerInputs?.Length??0);
        for(int i=0;i<count;i++)
        {
            if(!recallMain.Contains(i)&&!recallMidi.Contains(i))continue;
            var profile=players[i]?.Profile;
            if(profile==null||profile.IsBot)continue;
            void Check(InputDevice d,bool midi)
            {
                if(d==null||!d.added||choices.ContainsKey(d.deviceId))return;
                var slot=manager._playerInputs[i];
                var actions=(midi?slot?.Item2:slot?.Item1)?._actions;
                string current=midi?manager.GetPlayerMidiScheme(i):manager.GetPlayerInputScheme(i);
                if(actions==null||(!string.IsNullOrEmpty(current)&&current!=actions.DefaultScheme))return;
                var prefs=profile.ControlSchemes;
                if(!profile.IsGuest&&prefs!=null&&prefs.ContainsKey(d.layout))
                {
                    string name=prefs[d.layout];
                    var saved=previous.FirstOrDefault(s=>s.Name==name||s.Group==name);
                    if(saved!=null)
                    {
                        if(current!=saved.Name&&current!=saved.Group)choices[d.deviceId]=(d,saved.Group);
                        return;
                    }
                    if(actions.SupportedSchemes?.Any(t=>t==name)==true)return;
                }
                // Apply a fallback to this live action set only. A later change
                // of default must not be hidden by an auto-saved preference.
                var supported=actions.SupportedSchemes;
                string Token(string group)
                {
                    var s=previous.FirstOrDefault(r=>r.Group==group);
                    return s==null?null:supported?.FirstOrDefault(t=>t==s.Name||t==s.Group);
                }
                string wanted=Preferred(d,key=>Token(key)!=null);
                if(wanted==null)return;
                actions.SetScheme(Token(wanted));
                actions.UpdateAvailableMappings();
                actions.UpdateControlGlyphs();
                (midi?slot.Item2:slot.Item1).RefreshSupportedInstruments();
            }
            if(recallMain.Contains(i))Check(manager.GetPlayerMainDevice(i),false);
            if(recallMidi.Contains(i)&&manager.HasMidiPairing(i))Check(manager.GetPlayerMidiDevice(i),true);
        }
    }

    // Merely viewing an inherited default must not pin it to the profile.
    static IntPtr previewDevice;
    static string previewGroup;

    static void Remember(BindingsPage __instance)
    {
        var device=__instance.SelectedDevice;
        if(device==null||!device.added)return;
        var selection=Selected(__instance);
        bool unchanged=previewDevice==device.Pointer&&selection?.bindingGroup==previewGroup;
        previewDevice=IntPtr.Zero;
        if(!unchanged&&selection is not null)choices[device.deviceId]=(device,selection.bindingGroup);
    }

    internal static void CheckDevice(BindingsPage page)
    {
        if(!page||page.SelectedDevice==null||page._supportedSchemes==null)return;
        var current=Selected(page);
        if(current is not null&&!page._supportedSchemes.Any(s=>s.bindingGroup==current.bindingGroup))
            ShowActive(page,page.SelectedDevice);
    }

    static void ShowActive(BindingsPage __instance,InputDevice __0)
    {
        if(__0==null||!__0.added||__instance.SelectedDevice?.Pointer!=__0.Pointer||__instance._supportedSchemes==null)return;
        ResolvePreview(__instance,__0);
        previewDevice=__0.Pointer;
        previewGroup=Selected(__instance)?.bindingGroup;
    }

    static void ResolvePreview(BindingsPage __instance,InputDevice __0)
    {
        var manager=GlobalVariables.Input;
        int count=Math.Min(manager._playerInputs?.Length??0,GlobalVariables.Players?._players?.Length??0);
        for(int i=0;i<count;i++)
        {
            if(GlobalVariables.Players._players[i]?.Profile==null)continue;
            bool midi=manager.HasMidiPairing(i)&&manager.GetPlayerMidiDevice(i)?.Pointer==__0.Pointer;
            if(!midi&&manager.GetPlayerMainDevice(i)?.Pointer!=__0.Pointer)continue;
            string token=midi?manager.GetPlayerMidiScheme(i):manager.GetPlayerInputScheme(i);
            if(choices.TryGetValue(__0.deviceId,out var pendingChoice)&&pendingChoice.device.Pointer==__0.Pointer)
                token=pendingChoice.group;
            var selected=__instance._supportedSchemes.FirstOrDefault(c=>c.name==token||c.bindingGroup==token);
            if(selected is not null&&Selected(__instance)?.bindingGroup!=selected.bindingGroup)
                __instance.SetControlScheme(selected);
            if(selected is not null)return;
            break;
        }
        // An unpaired device has no player scheme to restore. The native
        // picker can retain the previous device's selection across a switch.
        var options=__instance._supportedSchemes;
        var current=Selected(__instance)?.bindingGroup;
        var next=choices.TryGetValue(__0.deviceId,out var choice) && choice.device.Pointer==__0.Pointer
            ? options.FirstOrDefault(c=>c.bindingGroup==choice.group) : null;
        if(next is null)
        {
            string preferred=Preferred(__0,id=>options.Any(c=>c.bindingGroup==id));
            if(preferred!=null)next=options.FirstOrDefault(c=>c.bindingGroup==preferred);
        }
        if(next is null&&options.Any(c=>c.bindingGroup==current))return;
        next??=options.FirstOrDefault(c=>c.name.EndsWith(".Default",StringComparison.Ordinal))
            ?? options.FirstOrDefault(c=>!Scheme.Custom(c.bindingGroup)) ?? options.FirstOrDefault();
        if(next is not null&&current!=next.bindingGroup)__instance.SetControlScheme(next);
    }

    // Add New Scheme supplies a bare layout ("Keyboard") where the native
    // scheme expects a control path ("<Keyboard>"). Use the matching builtin
    // family for specialized controller layouts, just as Copy Scheme does.
    static void DevicePath(PlayerActions __instance,ref string __1)
    {
        if(string.IsNullOrEmpty(__1)||__1.StartsWith("<")||
            GlobalVariables.Input?._defaultActions?.Pointer!=__instance.Pointer)return;
        string layout=__1;
        var paths=GlobalVariables.Input._defaultBindings.Schemes.Where(s=>!Scheme.Custom(s.GroupName))
            .Select(s=>s.DevicePath).Distinct().ToArray();
        __1=paths.FirstOrDefault(p=>p=="<"+layout+">")??
            paths.FirstOrDefault(p=>InputSystem.IsFirstLayoutBasedOnSecond(layout,p.Trim('<','>')))??layout;
    }

    static void Copied(InputControlScheme __1,InputControlScheme __result)
    {
        string from=__1.bindingGroup;
        original[__result.bindingGroup]=original.GetValueOrDefault(from,from);
    }

    static void Validate(Manager manager,Scheme[] records)
    {
        if(records==null||records.Length>128)throw new InvalidDataException("Invalid number of control schemes.");
        var defaults=manager._defaultBindings.Schemes.Where(c=>!Scheme.Custom(c.GroupName)).ToList();
        var names=new HashSet<string>(defaults.Select(c=>c.DisplayName),StringComparer.OrdinalIgnoreCase);
        var groups=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var s in records)
        {
            if(s==null||!Scheme.Custom(s.Group)||!groups.Add(s.Group)||string.IsNullOrWhiteSpace(s.Name)||s.Name.Length>64||
               s.Name.Any(char.IsControl)||!names.Add(s.Name)||s.Actions==null||!defaults.Any(c=>c.DevicePath==s.Device))
                throw new InvalidDataException($"Invalid or duplicate control scheme {s?.Name} on {s?.Device}.");
            foreach(var pair in s.Actions)
            {
                if(pair.Value==null||pair.Value.Count>128||manager.DefaultActions.Asset.FindAction(pair.Key,false)==null)
                    throw new InvalidDataException("Unknown action "+pair.Key);
                foreach(var b in pair.Value)
                    if(b?.Path==null||b.Path.Length>512||b.Path.Any(char.IsControl))
                        throw new InvalidDataException("Invalid binding in "+pair.Key);
            }
        }
    }

    static void Load(Manager manager)
    {
        owner=manager.Pointer;
        original.Clear();
        defaults.Clear();
        failed=false;
        last="[]";
        previous=Array.Empty<Scheme>();
        var saved=file.Load(items=>Validate(manager,items),
            message=>Debug.LogWarning("Rebinding: recovered the backup after "+message));
        saved??=LegacyProfiles.Import(manager,file,items=>Validate(manager,items));
        if(saved==null)return;
        foreach(var s in saved)
        {
            original[s.Group]=s.Original;
            s.EnsureNavigation(manager);
        }
        if(saved.Length>0)Scheme.Register(manager,saved,true);
        IndexDefaults(saved);
        previous=saved;
        last=Snapshot(saved);
        Debug.Log("Rebinding: restored "+saved.Length+" control schemes.");
    }

    static void Leave(BindingsPage __instance)
    {
        dialogs=__instance._dialogManager;
        if(owner==IntPtr.Zero||failed)
        {
            Notify("Your existing scheme files could not be read. They have been left untouched. Close the game and rename the StageTourRebinding folder under BepInEx/config before trying again.");
            return;
        }
        pending=true;
        Remember(__instance);
    }

    static void Notify(string text)
    {
        notice=text;
        notifyBy=Time.frameCount+300;
    }

    static void ShowNotice()
    {
        if(!dialogs||Time.frameCount>notifyBy){notice=null;return;}
        if(dialogs.IsDialogOpen)return;
        string text=notice;
        notice=null;
        var dismiss=DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>(
            (Action<Dialog>)(d=>{if(d&&d.isActiveAndEnabled)d.Dismiss();}));
        dialogs.SpawnOneButtonDialog("Check your controls",text,"OK",dismiss);
    }

    // Profiles store display names per concrete layout, including platform-
    // specific layouts and MIDI. Resolve old tokens by the stable edit group
    // before a name is reused. Update each preference once, after the save.
    static void MigratePreferences(Scheme[] before,Scheme[] after)
    {
        var changes=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var old in before)
        {
            var next=after.FirstOrDefault(s=>s.Group==old.Group);
            if(next?.Name==old.Name)continue;
            changes[old.Name]=next?.Name;
            changes[old.Group]=next?.Name;
        }
        var players=GlobalVariables.Players;
        if(changes.Count==0||players==null)return;
        bool dirty=false;
        var seen=new HashSet<IntPtr>();
        void Update(RebirthClient.Common.Players.Profile profile)
        {
            if(profile==null||profile.IsGuest||profile.IsBot||!seen.Add(profile.Pointer))return;
            var preferences=profile.ControlSchemes;
            if(preferences==null||preferences.Count==0)return;
            var keys=new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray(preferences.Count);
            preferences.Keys.CopyTo(keys,0);
            foreach(string key in keys)
            {
                string token=preferences[key];
                if(string.IsNullOrEmpty(token)||!changes.TryGetValue(token,out var next))continue;
                if(next==null)preferences.Remove(key);
                else preferences[key]=next;
                dirty=true;
            }
        }
        var profiles=players._profiles;
        for(int i=0;i<(profiles?.Count??0);i++)Update(profiles[i]);
        Update(players.MainProfile);
        var active=players._players;
        for(int i=0;i<(active?.Length??0);i++)Update(active[i]?.TryCast<RebirthClient.Common.Players.LocalPlayer>()?.Profile);
        if(dirty)players.Save();
    }

    static string Snapshot(Scheme[] records)=>file.Encode(records.Select(s=>s.ForComparison()).ToArray());

    static void Commit(Manager manager)
    {
        var data=Scheme.Read(manager.DefaultActions.Asset);
        foreach(var record in data)
        {
            record.Original=original.GetValueOrDefault(record.Group);
            var keys=defaults.Where(pair=>pair.Value==record.Group).Select(pair=>pair.Key).OrderBy(k=>k,StringComparer.Ordinal).ToArray();
            record.DefaultFor=keys.Length>0?keys:null;
        }
        Validate(manager,data);
        bool repaired=false;
        foreach(var record in data)repaired|=record.EnsureNavigation(manager);
        var encoded=Snapshot(data);
        if(encoded!=last)
        {
            file.Save(data,items=>Validate(manager,items),
                ()=>Scheme.Register(manager,data,repaired),()=>Scheme.Register(manager,previous,true));
            var before=previous;
            IndexDefaults(data);
            previous=data;
            last=encoded;
            MigratePreferences(before,data);
            Debug.Log($"Rebinding: saved {data.Length} custom schemes.");
        }
        else if(repaired)Scheme.Register(manager,data,true);
        if(repaired)Notify("Essential menu inputs were missing, so their original bindings have been restored. Your gameplay assignments are unchanged.");
    }

    // A splash-screen edit can precede joining. Match the exact device once
    // the game pairs it. Never apply it to the next arbitrary local player.
    static bool Activate(Manager manager,InputDevice device,string wanted)
    {
        if(device==null || !device.added || string.IsNullOrEmpty(wanted))return true;
        var chosen=manager._defaultBindings.Schemes.FirstOrDefault(c=>c.GroupName==wanted);
        if(chosen==null)return true;
        int count=Math.Min(manager._playerInputs?.Length??0,GlobalVariables.Players?._players?.Length??0);
        for(int i=0;i<count;i++)
        {
            if(GlobalVariables.Players._players[i]?.Profile==null)continue;
            bool midi=manager.HasMidiPairing(i)&&manager.GetPlayerMidiDevice(i)?.Pointer==device.Pointer;
            if(!midi&&manager.GetPlayerMainDevice(i)?.Pointer!=device.Pointer)continue;
            var supported=midi?manager.GetPlayerSupportedMidiSchemes(i):manager.GetPlayerSupportedInputSchemes(i);
            string choice=supported?.FirstOrDefault(token=>token==wanted||token==chosen.DisplayName);
            if(choice==null)return true;
            string current=midi?manager.GetPlayerMidiScheme(i):manager.GetPlayerInputScheme(i);
            if(current!=choice)
            {
                if(midi)manager.SetPlayerMidiScheme(i,choice);
                else manager.SetPlayerInputScheme(i,choice);
            }
            var profile=GlobalVariables.Players._players[i].Profile;
            if(!profile.IsGuest&&profile.ControlSchemes!=null)
            {
                var preferences=profile.ControlSchemes;
                if(!preferences.ContainsKey(device.layout)||preferences[device.layout]!=choice)
                {
                    preferences[device.layout]=choice;
                    GlobalVariables.Players.Save();
                }
            }
            return true;
        }
        return false;
    }

    internal static void Tick()
    {
        if(notice!=null)ShowNotice();
        bool joined=recallMain.Count!=0||recallMidi.Count!=0;
        if(owner!=IntPtr.Zero && !pending&&!joined)return;
        var manager=GlobalVariables.Input;
        if(manager?._defaultActions?.Asset?.m_ControlSchemes==null||manager._defaultBindings?.Schemes==null)return;
        bool loading=owner!=manager.Pointer;
        try
        {
            if(loading)Load(manager);
            if(!pending&&!joined)return;
            bool save=pending;
            pending=false;
            if(save)Commit(manager);
            if(joined)Recall(manager);
            recallMain.Clear();
            recallMidi.Clear();
            foreach(var pair in choices.ToArray())
                if(Activate(manager,pair.Value.device,pair.Value.group))choices.Remove(pair.Key);
            SettingsEntry.UpdatePlayers();
        }
        catch(Exception e)
        {
            IndexDefaults(previous);
            if(loading)failed=true;
            else Notify("Stage Tour could not save or apply all of your changes. Check the active scheme before playing. If this continues, check the BepInEx log.");
            recallMain.Clear();
            recallMidi.Clear();
            choices.Clear();
            Debug.LogError("Rebinding: could not load or apply controls. "+e);
        }
    }
}
