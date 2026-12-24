using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Menu.Bindings;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Rows = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.InputSystem.InputBinding>;
using Editing = RebirthClient.Common.Input.InputActionExtensions;

namespace TourKeys;

internal static class SchemeTools
{
    internal static BindingsPage RenamePage { get; private set; }
    static BindingsPage editing;
    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(BindingsPage),nameof(BindingsPage.PromptEditCurrentScheme)),
            prefix:new HarmonyMethod(typeof(SchemeTools),nameof(EditingScheme)));
        h.Patch(AccessTools.Method(typeof(RebirthClient.Common.Input.Actions.PlayerActions),"DeleteControlScheme"),
            postfix:new HarmonyMethod(typeof(SchemeTools),nameof(Deleted)));
    }

    static bool EditingScheme(BindingsPage __instance)
    {
        editing=__instance;
        var current=SchemeStore.Selected(editing);
        if(!Scheme.Custom(current?.bindingGroup)||!Current(editing,current.bindingGroup))return true;
        Offer(editing,current);
        return false;
    }

    // The native callback deletes the asset but can leave its rows selected.
    static void Deleted(InputControlScheme __0)
    {
        var page=editing;
        if(!Scheme.Custom(__0.bindingGroup)||!Current(page,__0.bindingGroup))return;
        var list=page._supportedSchemes.Where(s=>s.bindingGroup!=__0.bindingGroup).ToArray();
        var fallback=list.FirstOrDefault(s=>s.bindingGroup==SchemeStore.Original(__0.bindingGroup))??
            list.FirstOrDefault(s=>!Scheme.Custom(s.bindingGroup));
        if(fallback is null)return;
        page._supportedSchemes=new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<InputControlScheme>(list);
        page.SetControlScheme(fallback);
        page.Refresh();
    }

    // Keep the native preset copy prompt. For an editable scheme all
    // management actions live together in a controller-friendly list.
    static void Offer(BindingsPage page,InputControlScheme current)
    {
        var device=page.SelectedDevice;
        var id=current.bindingGroup;
        var layout=SchemeStore.Layout(device);
        var serial=InstrumentIdentity.UniqueDevice(device);
        bool general=SchemeStore.IsDefault(layout,id);
        bool exact=SchemeStore.IsDefault(serial,id);
        string status=exact && general?"Default for this device and layout":exact?"Default for this device":
            general?"Default for this layout":"Defaults apply when a player has no saved choice.";
        var empty=new Il2CppSystem.Collections.Generic.List<InputDevice>();
        var list=page._dialogManager.SpawnListDialog<InputDevice>("Edit Control Scheme",current.name+"\n"+status,
            empty.Cast<Il2CppSystem.Collections.Generic.IEnumerable<InputDevice>>(),null,null,
            "Cancel",DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d=>d.Dismiss())));
        void Add(string title,Action action)
        {
            list.SpawnListButton(title,DelegateSupport.ConvertDelegate<UnityAction>((Action)(()=>
            {
                if(!list||!list.isActiveAndEnabled||!Current(page,id)||page.SelectedDevice.Pointer!=device.Pointer)return;
                list.Dismiss();
                action();
            })));
        }
        Add("Rename",()=>{RenamePage=page;page.PromptRenameScheme(current);});
        Add("Create Copy",()=>page.PromptCopyScheme(current));
        void Toggle(string key)
        {
            if(key!=layout&&key!=InstrumentIdentity.UniqueDevice(device))return;
            SchemeStore.ToggleDefault(key,id);
            page.Refresh();
        }
        Add(general?"Clear Layout Default":"Set as Layout Default",()=>Toggle(layout));
        if(serial!=null)Add(exact?"Clear Device Default":"Set as Device Default",()=>Toggle(serial));
        Add("Restore Defaults",()=>Prompt(page,current));
        Add("Delete",()=>
        {
            Il2CppSystem.Action<Dialog> Choice(bool yes)=>
                DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d=>
                {
                    if(!d||!d.isActiveAndEnabled)return;
                    d.Dismiss();
                    if(!yes||!Current(page,id)||page.SelectedDevice.Pointer!=device.Pointer)return;
                    GlobalVariables.Input.DefaultActions.DeleteControlScheme(current);
                }));
            page._dialogManager.SpawnTwoButtonDialog("Delete Control Scheme",
                $"Delete {current.name} and its saved defaults? This cannot be undone.",
                "Delete",Choice(true),"Cancel",Choice(false));
        });
    }

    static bool Current(BindingsPage page,string id) => page && page.isActiveAndEnabled &&
        page._page.IsCurrentPage && page.SelectedDevice?.added==true && SchemeStore.Selected(page)?.bindingGroup==id;

    static void Prompt(BindingsPage page,InputControlScheme current)
    {
        var asset=GlobalVariables.Input.DefaultActions.Asset;
        string id=current.bindingGroup;
        string source=SchemeStore.Original(id);
        string device=current.deviceRequirements[0].controlPath;
        var presets=asset.m_ControlSchemes.Where(s=> !Scheme.Custom(s.bindingGroup) &&
            s.deviceRequirements.Count==1 && s.deviceRequirements[0].controlPath==device).ToArray();
        var preset=presets.FirstOrDefault(s=>s.bindingGroup==source)??presets.FirstOrDefault();
        if(preset is null)return;
        Il2CppSystem.Action<Dialog> OnChoice(bool accept) =>
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(d=>
            {
                if(!d||!d.isActiveAndEnabled)return;
                d.Dismiss();
                if(!accept||!Current(page,id))return;
                try {Reset(page,asset,id,preset.bindingGroup);}
                catch(Exception error)
                {
                    Debug.LogWarning("Rebinding: could not reset the current scheme. "+error);
                    page._dialogManager.SpawnOneButtonDialog("Reset failed","Your bindings have been kept.","OK",OnChoice(false));
                }
            }));
        page._dialogManager.SpawnTwoButtonDialog("Reset control scheme",
            $"Replace all bindings in {current.name} with the {Editing.GetLocalizedName(preset)} defaults?",
            "Reset",OnChoice(true),"Cancel",OnChoice(false));
    }

    // Replace only this group's rows. Keep its stable identifier, name,
    // device, other schemes and the game's scheme ordering data intact.
    static void Reset(BindingsPage page,InputActionAsset asset,string id,string source)
    {
        var changes=new List<(InputActionMap map,Rows before,Rows after)>();
        foreach(var map in asset.m_ActionMaps)
        {
            if(map.name=="Settings" || map.m_Bindings==null)continue;
            var next=new List<InputBinding>();
            var copies=new List<InputBinding>();
            foreach(var row in map.m_Bindings)
            {
                var groups=(row.groups??"").Split(';');
                if(groups.Contains(id))
                {
                    if(groups.Length==1)continue;
                    row.groups=string.Join(";",groups.Where(g=>g!=id));
                }
                next.Add(row);
                if(groups.Contains(source))copies.Add(row);
            }
            if(copies.Count==0 && next.Count==map.m_Bindings.Length)continue;
            var result=new Rows(next.Concat(copies).ToArray());
            for(int i=next.Count;i<result.Length;i++)
            {
                var row=result[i];
                row.groups=id;
                row.GenerateId();
                result[i]=row;
            }
            changes.Add((map,map.m_Bindings,result));
        }
        try
        {
            foreach(var change in changes)
            {
                change.map.m_Bindings=change.after;
                change.map.OnBindingModified();
            }
            page.Refresh();
        }
        catch
        {
            foreach(var change in changes)
            {
                change.map.m_Bindings=change.before;
                change.map.OnBindingModified();
            }
            page.Refresh();
            throw;
        }
    }
}
