using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RebirthClient.Common.Input.Bindings;
using UnityEngine.InputSystem;
using Manager=RebirthClient.Common.Input.InputManager;
using Row=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<RebirthClient.Common.Input.Bindings.PlayerBinding>;
using Registry=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<RebirthClient.Common.Input.Bindings.PlayerControlScheme>;

namespace TourKeys;

internal sealed class Scheme
{
    public string Name {get;set;}
    public string Group {get;set;}
    public string Device {get;set;}
    // Group is the immutable custom-GUID in both the editor and the file.
    // Optional keys keep defaults in the same atomic transaction as the rows.
    public string[] DefaultFor {get;set;}
    public string Original {get;set;}
    public Dictionary<string,List<Stroke>> Actions {get;set;}=new();

    // The game can rebuild Menu actions before gameplay actions on reload.
    // Ignore key order for change detection only. Input order within an
    // action still matters, and the live scheme retains the game's ordering.
    internal Scheme ForComparison()
    {
        var copy=(Scheme)MemberwiseClone();
        copy.Actions=Actions.OrderBy(pair=>pair.Key,StringComparer.Ordinal)
            .ToDictionary(pair=>pair.Key,pair=>pair.Value,StringComparer.Ordinal);
        return copy;
    }

    public sealed class Stroke
    {
        public string Path {get;set;}
        public string Name {get;set;}
        public string Interactions {get;set;}
        public string Processors {get;set;}
        public bool Composite {get;set;}
        public bool Part {get;set;}
    }

    internal static bool Custom(string group)=>group?.StartsWith("custom-",StringComparison.Ordinal)==true &&
        Guid.TryParseExact(group.Substring(7),"D",out _);

    internal static Scheme[] Read(InputActionAsset asset)
    {
        var schemes=new Dictionary<string,Scheme>(StringComparer.OrdinalIgnoreCase);
        foreach(var scheme in asset.m_ControlSchemes)
        {
            if(!Custom(scheme.bindingGroup))continue;
            if(scheme.deviceRequirements.Count!=1)throw new InvalidDataException("Expected one input device per scheme.");
            schemes.Add(scheme.bindingGroup,new Scheme{
                Group=scheme.bindingGroup,Name=scheme.name,Device=scheme.deviceRequirements[0].controlPath
            });
        }
        if(schemes.Count>0)
        foreach(var map in asset.m_ActionMaps)
        {
            // Stage Tour generates Settings/Settings from the scheme ordering
            // fields. Its processor has no control path and is never editable.
            if(map.name=="Settings"||map.m_Bindings==null)continue;
            foreach(var row in map.m_Bindings)
            foreach(string group in (row.groups??"").Split(';'))
            {
                if(!schemes.TryGetValue(group,out var scheme))continue;
                string action=row.action;
                if(action?.StartsWith("{")==true)action=map.FindAction(action,true).name;
                var key=map.name+"/"+action;
                if(!scheme.Actions.TryGetValue(key,out var list))scheme.Actions.Add(key,list=new());
                list.Add(new Stroke{
                    Name=row.name,Path=row.effectivePath,Interactions=row.effectiveInteractions,Processors=row.effectiveProcessors,
                    Composite=row.isComposite,Part=row.isPartOfComposite
                });
            }
        }
        return schemes.Values.ToArray();
    }

    PlayerControlScheme Template(Manager manager)
    {
        var presets=manager._defaultBindings.Schemes.Where(s=>s.DevicePath==Device&&!Custom(s.GroupName)).ToList();
        var source=presets.FirstOrDefault(s=>s.GroupName==Original)??presets.FirstOrDefault();
        if(source==null)throw new InvalidDataException("Unsupported device "+Device);
        return source;
    }

    // A blank gameplay scheme still needs a way to navigate back to Settings.
    // Respect valid replacements and the smaller native MIDI menu layout.
    internal bool EnsureNavigation(Manager manager)
    {
        var source=Template(manager);
        bool changed=false;
        foreach(string key in new[]{"Menu/Green","Menu/Red","Menu/Up","Menu/Down","Menu/Left","Menu/Right","Menu/Start"})
        {
            if(Actions.TryGetValue(key,out var rows)&&rows.Any(r=>!string.IsNullOrEmpty(r.Path)))continue;
            if(!source.Bindings.ContainsKey(key))continue;
            Actions[key]=source.Bindings[key].Select(b=>new Stroke{
                Path=b.Path,Name=b.Name,Interactions=b.Interactions,Processors=b.Processors,
                Composite=b.IsComposite,Part=b.IsPartOfComposite
            }).ToList();
            changed=true;
        }
        return changed;
    }

    internal PlayerControlScheme Create(Manager manager)
    {
        var source=Template(manager);
        var user=new PlayerControlScheme(Name,Group,Device,false){
            DevicePath=Device, LeftySwapsHatDirections=source.LeftySwapsHatDirections,
            GuitarOrdering=source.GuitarOrdering,DrumsOrdering=source.DrumsOrdering,
            GamepadOrdering=source.GamepadOrdering,VocalsOrdering=source.VocalsOrdering
        };
        foreach(var pair in Actions)
        {
            var bindings=new Row(pair.Value.Count);
            int i=0;
            foreach(var entry in pair.Value)
                bindings[i++]=new PlayerBinding{Path=entry.Path,Name=entry.Name,Interactions=entry.Interactions,
                    Processors=entry.Processors,IsComposite=entry.Composite,IsPartOfComposite=entry.Part};
            user.Bindings[pair.Key]=bindings;
        }
        return user;
    }

    internal static void Register(Manager manager,Scheme[] records,bool rebuild=false)
    {
        var before=manager._defaultBindings.Schemes;
        var all=before.Where(c=>!Custom(c.GroupName)).ToList();
        foreach(var record in records)all.Add(record.Create(manager));
        manager._defaultBindings.Schemes=new Registry(all.ToArray());
        try {PlayerSync.Push(manager,rebuild);}
        catch {manager._defaultBindings.Schemes=before;throw;}
    }
}
