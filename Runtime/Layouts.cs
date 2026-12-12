using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using static TourKeys.Names;

namespace TourKeys
{
    internal sealed class Preset
    {
        readonly string title;
        readonly Action apply;
        Preset(string label,Action change) { title=label; apply=change; }
        public override string ToString() => title;
        public void Use() => apply();
        public static string[] MainKeys(Scheme s,string map)
        {
            if(map==Guitar) return Colors.Select(c=>map+"/"+c).ToArray();
            if(map==Four || map==Five) return Enumerable.Range(1,map==Four ? 4 : 5).Select(i=>map+"/Lane"+i).ToArray();
            if(map==Drums) return s.Keys(map).Where(k=>k.EndsWith("Pad") || k.EndsWith("Cymbal") || k.EndsWith("/Kick")).ToArray();
            return new string[0];
        }
        public static void Assign(Scheme s,string map,string[] inputs)
        {
            var keys=MainKeys(s,map);
            if(inputs.Length!=keys.Length) throw new ArgumentException("Wrong number of inputs.");
            for(int i=0;i<keys.Length;i++) s.Check(keys[i],new[]{inputs[i]});
            for(int i=0;i<keys.Length;i++) s.Set(keys[i],inputs[i]);
            if(map==Five && s.Rows.ContainsKey(map+"/Lane3Alt")) s.Set(map+"/Lane3Alt");
        }
        public static Preset[] For(Scheme s,string map)
        {
            var all=new List<Preset>();
            string key(string name)=>map+"/"+name;
            string path(string name)=>s.Device+"/"+name;
            void add(string label,Action change)=>all.Add(new Preset(label,change));
            void layout(string label,string inputs,string power=null)
            {
                add(label,()=>{
                    var lanes=inputs.Split(' ').Select(path).ToArray();
                    Assign(s,map,lanes);
                    if(power!=null) s.Set(key("Power"),path(power));
                    // Match the native Classic practice controls when bumpers become lanes.
                    if(s.Device=="<Gamepad>")
                    {
                        void relocate(string action,string stick)
                        {
                            if(!s.Rows.TryGetValue(key(action),out var shortcuts) || !shortcuts.Intersect(lanes).Any()) return;
                            var kept=shortcuts.Except(lanes).ToArray();
                            s.Set(key(action),kept.Length==0 ? new[]{path(stick)} : kept);
                        }
                        relocate("SpeedUp","rightStickPress");
                        relocate("SpeedDown","leftStickPress");
                    }
                });
            }
            void swap(string left,string right)
            {
                var prev=s.Rows[key(left)];
                s.Set(key(left),s.Rows[key(right)]);
                s.Set(key(right),prev);
            }
            if(s.Device=="<Keyboard>")
            {
                if(map==Guitar)
                {
                    foreach(var frets in new[]{"z x c v b","f1 f2 f3 f4 f5","leftShift z x c v","a s d f g","1 2 3 4 5"})
                    {
                        add((frets.StartsWith("leftShift") ? "Shift Z X C V" : frets.ToUpperInvariant())+" · ↑ ↓ · Space",()=>{
                            Assign(s,map,frets.Split(' ').Select(path).ToArray());
                            s.Set(key("StrumUp"),path("upArrow")); s.Set(key("StrumDown"),path("downArrow"));
                            s.Set(key("Power"),path("space"));
                        });
                    }
                    add("Strum only · Right Shift / Ctrl",()=>{
                        s.Set(key("StrumUp"),path("rightShift"));
                        s.Set(key("StrumDown"),path("rightCtrl"));
                    });
                }
                if(map==Five)
                {
                    layout("D F J K L","d f j k l");
                    layout("S D J K L","s d j k l");
                    layout("A S D F G","a s d f g");
                    layout("D F Space J K · Enter power","d f space j k","enter");
                    layout("F1 F2 F3 F4 F5","f1 f2 f3 f4 f5");
                    add("S D F or J K L · dual centre",()=>{
                        Assign(s,map,"s d f k l".Split(' ').Select(path).ToArray());
                        s.Set(key("Lane3Alt"),path("j"));
                    });
                }
                if(map==Four)
                {
                    layout("Q W Num7 Num8 · Space power","q w numpad7 numpad8","space");
                    layout("S D K L","s d k l"); layout("D F J K","d f j k");
                    layout("A S K L","a s k l");
                }
            }
            if(s.Device=="<Gamepad>" && (map==Four || map==Five))
            {
                if(map==Five)
                {
                    layout("PS2 · LT LB RB RT A","leftTrigger leftShoulder rightShoulder rightTrigger buttonSouth","select");
                    layout("Festival · ← → X Y B","dpad/left dpad/right buttonWest buttonNorth buttonEast","rightTrigger");
                    layout("Reversed · RT RB LB LT A","rightTrigger rightShoulder leftShoulder leftTrigger buttonSouth","select");
                }
                else
                {
                    layout("Shoulders · LT LB RB RT","leftTrigger leftShoulder rightShoulder rightTrigger","buttonSouth");
                    layout("Reversed · RT RB LB LT","rightTrigger rightShoulder leftShoulder leftTrigger","buttonSouth");
                    layout("Festival · ← → X B","dpad/left dpad/right buttonWest buttonEast","rightTrigger");
                }
            }
            if(s.Device=="<FiveFretGuitar>" && map==Guitar)
            {
                foreach(bool solo in new[]{true,false})
                    add(solo?"Add solo frets":"Add touch frets",()=>{
                        foreach(var c in Colors)
                            s.Set(key(c),s.Rows[key(c)].Concat(new[]{(solo?"<RockBandGuitar>/solo":"<GuitarHeroGuitar>/touch")+c}).Distinct().ToArray());
                    });
            }
            if(map==Guitar && s.Rows.ContainsKey(key("Tilt"))) add("Disable tilt · keep power",()=>s.Set(key("Tilt")));
            if(map==Drums)
            {
                add("Reverse the four pads",()=>{ swap("RedPad","GreenPad"); swap("YellowPad","BluePad"); });
                if(s.Rows.ContainsKey(key("BlueCymbal"))) add("Swap blue / green cymbals",()=>swap("BlueCymbal","GreenCymbal"));
            }
            if(map==Guitar || map==Four || map==Five)
                add("Mirror current layout",()=>{
                    var keys=MainKeys(s,map);
                    for(int i=0;i<keys.Length/2;i++) swap(Part(keys[i]),Part(keys[keys.Length-1-i]));
                });
            if(s.Rows.ContainsKey(key("SpeedUp")))
                add("Disable practice shortcuts",()=>{ s.Set(key("SpeedUp")); s.Set(key("SpeedDown")); s.Set(key("ResetSection")); });
            add("Reset this page to original",()=>{ foreach(var k in s.Keys(map).ToArray()) s.Set(k,s.Original[k]); });
            return all.ToArray();
        }
    }

    internal sealed class Layouts
    {
        public readonly Scheme[] Schemes;
        public int Pending=>Schemes.Sum(s=>s.Pending);
        public Layouts(IEnumerable<Scheme> schemes)
        {
            var order=Titles.Keys.ToArray();
            Schemes=schemes.OrderBy(s=>Array.IndexOf(order,s.Id)).ToArray();
            if(Schemes.Select(s=>s.Id).Distinct().Count()!=Schemes.Length)
                throw new InvalidDataException("Duplicate control scheme.");
        }
        public IEnumerable<string> Conflicts()
        {
            foreach(var s in Schemes)
                foreach(var map in s.Maps)
                    foreach(var warning in s.Conflicts(map))
                        yield return s+" · "+Group(map)+"\n"+warning;
        }
        // A profile is a complete layout expressed as differences from the stock schemes.
        public string Export()
        {
            var edits=Schemes.Where(s=>s.Custom).ToDictionary(s=>s.Id,s=>
                s.Rows.Where(kv=>!s.Original[kv.Key].SequenceEqual(kv.Value)).ToDictionary(kv=>kv.Key,kv=>kv.Value));
            return JsonSerializer.Serialize(new {Format="TourKeys/1",Layouts=edits},Scheme.Json);
        }
        static IEnumerable<JsonProperty> Fields(JsonElement obj)
        {
            if(obj.ValueKind!=JsonValueKind.Object) throw new InvalidDataException("Expected a profile object.");
            var seen=new HashSet<string>();
            foreach(var field in obj.EnumerateObject())
            {
                if(!seen.Add(field.Name)) throw new InvalidDataException("Repeated profile field "+field.Name+".");
                yield return field;
            }
        }
        public void Import(string json)
        {
            if(string.IsNullOrWhiteSpace(json) || json.Length>524288) throw new InvalidDataException("Empty or oversized profile.");
            try
            {
                using var doc=JsonDocument.Parse(json.TrimStart('\uFEFF'),new JsonDocumentOptions { MaxDepth=16 });
                var root=Fields(doc.RootElement).ToDictionary(p=>p.Name,p=>p.Value);
                if(!root.TryGetValue("Format",out var format) || format.ValueKind!=JsonValueKind.String ||
                    format.GetString()!="TourKeys/1" || !root.TryGetValue("Layouts",out var layouts))
                    throw new InvalidDataException("Select a TourKeys profile.");
                // Validate the complete import before changing a single live row.
                var staged=Schemes.ToDictionary(s=>s.Id,s=>Scheme.Copy(s.Original));
                foreach(var item in Fields(layouts))
                {
                    var scheme=Schemes.SingleOrDefault(s=>s.Id==item.Name);
                    if(scheme==null) throw new InvalidDataException("Unknown profile scheme "+item.Name+".");
                    foreach(var kv in Fields(item.Value))
                    {
                        if(kv.Value.ValueKind!=JsonValueKind.Array || kv.Value.GetArrayLength()>128)
                            throw new InvalidDataException("Expected an input list.");
                        string[] paths=kv.Value.EnumerateArray().Select(p=>p.ValueKind==JsonValueKind.String
                            ? p.GetString() : throw new InvalidDataException("Expected an input path.")).ToArray();
                        scheme.Check(kv.Name,paths);
                        staged[item.Name][kv.Name]=paths;
                    }
                }
                foreach(var s in Schemes) s.Rows=staged[s.Id];
            }
            catch(JsonException error) { throw new InvalidDataException("Invalid TourKeys profile.",error); }
        }
    }
}
