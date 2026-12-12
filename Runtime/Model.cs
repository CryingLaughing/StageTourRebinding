using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TourKeys
{
    internal static class Names
    {
        public const string Guitar="FiveFretGuitar", Four="FourLaneGamepad", Five="FiveLaneGamepad",
            Drums="FourLaneDrums", Menu="Menu", Vocals="Vocals";
        public static readonly string[] Groups={Guitar,Four,Five,Drums,Vocals,Menu};
        public static readonly string[] Colors={"Green","Red","Yellow","Blue","Orange"};
        public static readonly Dictionary<string,string> Titles=new Dictionary<string,string>{
            ["Keyboard.Default"]="Keyboard",
            ["Keyboard.KeyJam"]="KeyJam",
            ["Gamepad.Controller.Default"]="Controller · Default",
            ["Gamepad.Controller.Shoulders"]="Controller · Classic",
            ["Gamepad.OtherGuitar"]="Other Guitar · Gamepad",
            ["Gamepad.RoGuitar"]="Stage Tour Guitar · Gamepad",
            ["FiveFretGuitar.Default"]="Guitar · Native",
            ["FourLaneDrums.Default"]="Drums · Native",
            ["MidiDevice.Drumkit.Default"]="MIDI · Drumkit",
            ["MidiDevice.Drumkit.SwappedCymbals"]="MIDI · Swapped cymbals",
            ["MidiDevice.Keyboard"]="MIDI · Piano Keyboard"
        };
        public static string Title(string id) => Titles[id];
        public static string Group(string id)
        {
            switch(id) {
                case Four: return "Arcade · 4 lanes";
                case Five: return "Arcade · 5 lanes";
                case Guitar: return "Guitar · Lead & Groove";
                case Drums: return "Drums";
                case Menu: return "Menus & pause";
                default: return id;
            }
        }
        public static string Part(string key) => key.Substring(key.IndexOf('/')+1);
        public static string Section(string key) => key.Split('/')[0];
        static string Words(string v)
        {
            v=Regex.Replace(v,@"(?<=[a-z])(?=[A-Z0-9])"," ");
            return char.ToUpperInvariant(v[0])+v.Substring(1);
        }
        public static string Action(string key)
        {
            string part=Part(key), map=Section(key);
            if(part.StartsWith("Lane"))
            {
                int number=part[4]-'0';
                return number+"   "+Colors[number-1+(number>=3&&map==Four?1:0)] +
                    (part.EndsWith("Alt") ? " (alternate)" : "");
            }
            if(map==Guitar && Colors.Contains(part)) return part+" fret";
            switch(part)
            {
                case "Power": return "Stage Power";
                case "SpeedUp": return "Practice · Faster";
                case "SpeedDown": return "Practice · Slower";
                case "ResetSection": return "Practice · Reset";
                case "Start": return "Menu / Pause";
                case "Select": return "Secondary menu";
                case "Green": return "Green / Confirm";
                case "Red": return "Red / Back";
                default: return Words(part);
            }
        }
        static readonly Dictionary<string,string> Display=new Dictionary<string,string>{
            ["buttonSouth"]="A / Cross",["buttonEast"]="B / Circle",["buttonWest"]="X / Square",["buttonNorth"]="Y / Triangle",
            ["leftTrigger"]="LT / L2",["rightTrigger"]="RT / R2",["leftShoulder"]="LB / L1",["rightShoulder"]="RB / R1",
            ["select"]="View / Select",["start"]="Menu / Start",["leftStickPress"]="LS / L3",["rightStickPress"]="RS / R3",
            ["spPedal"]="Power pedal",["backquote"]="Backquote  `",["quote"]="Quote  '",["semicolon"]="Semicolon  ;",
            ["slash"]="Slash  /",["backslash"]="Backslash  \\",["leftBracket"]="Left bracket  [",["rightBracket"]="Right bracket  ]",
            ["period"]="Period  .",["comma"]="Comma  ,",["minus"]="Minus  -",["equals"]="Equals  ="
        };
        public static string Input(string path)
        {
            string name=Part(path);
            if(Display.ContainsKey(name)) return Display[name];
            if(name.StartsWith("note")) return "Note "+int.Parse(name.Substring(4));
            if(name.StartsWith("f") && name.Length>1 && char.IsDigit(name[1])) return name.ToUpperInvariant();
            return Words(name.Replace("dpad/","D-pad ").Replace("/"," ")).Replace("Kick1","Kick 1");
        }
        public static string Join(IEnumerable<string> paths)
        {
            string result=string.Join("   /   ",paths.Select(Input));
            return result.Length==0 ? "Unassigned" : result;
        }
        public static string[] Controls(string device)
        {
            var options=new List<string>();
            Action<string> add = list=>options.AddRange(list.Split(' ').Select(x=>device+"/"+x));
            switch(device)
            {
                case "<Keyboard>":
                    add("a b c d e f g h i j k l m n o p q r s t u v w x y z 1 2 3 4 5 6 7 8 9 0");
                    add("space enter tab escape backspace upArrow downArrow leftArrow rightArrow leftShift rightShift leftCtrl rightCtrl leftAlt rightAlt alt");
                    add("backquote quote semicolon comma period slash backslash leftBracket rightBracket minus equals");
                    add("pageUp pageDown home end insert delete capsLock numLock scrollLock pause contextMenu");
                    add("numpad0 numpad1 numpad2 numpad3 numpad4 numpad5 numpad6 numpad7 numpad8 numpad9 numpadEnter numpadDivide numpadMultiply numpadPlus numpadMinus numpadPeriod numpadEquals");
                    for(int i=1;i<=24;i++) add("f"+i);
                    break;
                case "<Gamepad>":
                    add("buttonSouth buttonEast buttonWest buttonNorth leftTrigger leftShoulder rightShoulder rightTrigger select start");
                    add("dpad/up dpad/down dpad/left dpad/right leftStickPress rightStickPress");
                    foreach(var s in new[]{"leftStick","rightStick"})
                        foreach(var direction in new[]{"up","down","left","right","x","y"}) add(s+"/"+direction);
                    break;
                case "<MidiDevice>":
                    for(int i=0;i<=127;i++) add("note"+i.ToString("000"));
                    add("pitchBend");
                    break;
                case "<FiveFretGuitar>":
                    add("greenFret redFret yellowFret blueFret orangeFret dpad/up dpad/down dpad/left dpad/right select start tilt whammy");
                    foreach(var c in Colors) options.Add("<RockBandGuitar>/solo"+c);
                    foreach(var c in Colors) options.Add("<GuitarHeroGuitar>/touch"+c);
                    options.Add("<GuitarHeroGuitar>/spPedal");
                    foreach(var dir in new[]{"up","down","left","right"}) options.Add("<RiffmasterGuitar>/leftStick/"+dir);
                    break;
                case "<FourLaneDrumkit>":
                    add("redPad yellowPad bluePad greenPad yellowCymbal blueCymbal greenCymbal kick1 kick2 buttonSouth buttonEast buttonWest buttonNorth dpad/up dpad/down dpad/left dpad/right select start");
                    break;
                default: throw new InvalidDataException("Unknown device type.");
            }
            return options.ToArray();
        }
    }

    internal sealed class Scheme
    {
        public readonly string Id, Device;
        public readonly string[] Choices;
        public readonly Dictionary<string,string[]> Original;
        public Dictionary<string,string[]> Saved { get; private set; }
        public Dictionary<string,string[]> Rows;
        readonly JsonObject stock;
        string source;
        internal static readonly JsonSerializerOptions Json = new JsonSerializerOptions {
            Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping, MaxDepth=16
        };
        static JsonObject ReadDocument(string text)
        {
            if(string.IsNullOrWhiteSpace(text) || text.Length>524288)
                throw new InvalidDataException("Empty or oversized control scheme.");
            return JsonNode.Parse(text.TrimStart('\uFEFF'),documentOptions:new JsonDocumentOptions { MaxDepth=16 })
                as JsonObject ?? throw new InvalidDataException("Expected a control scheme document.");
        }
        static JsonObject Bindings(JsonObject root,string name,out string device)
        {
            if(root["Version"]?.GetValue<int>()!=1 || root["Schemes"] is not JsonArray schemes ||
                schemes.Count!=1 || schemes[0] is not JsonObject map || map["DisplayName"]?.GetValue<string>()!=name ||
                map["Bindings"] is not JsonObject bindings || map["DevicePath"] is not JsonValue input)
                throw new InvalidDataException("Unsupported control scheme.");
            device=input.GetValue<string>();
            return bindings;
        }
        static string PathOf(JsonNode value)
        {
            string path=(value is JsonObject obj ? obj["Path"] : value)?.GetValue<string>();
            return path ?? throw new InvalidDataException("Invalid input path.");
        }
        static Dictionary<string,string[]> Read(JsonObject map)
        {
            return map.Where(kv=>Names.Groups.Contains(Names.Section(kv.Key)))
                .ToDictionary(kv=>kv.Key,kv=>kv.Value.AsArray().Select(PathOf).ToArray());
        }
        internal static Dictionary<string,string[]> Copy(Dictionary<string,string[]> rows)
            => rows.ToDictionary(kv=>kv.Key,kv=>(string[])kv.Value.Clone());
        public Scheme(string id,string original,string current)
        {
            Id=id;
            stock=Bindings(ReadDocument(original),id,out Device);
            Original=Read(stock);
            Choices=Names.Controls(Device);
            source=current;
            Saved=Read(Bindings(ReadDocument(current),id,out string currentDevice));
            if(Device!=currentDevice || Original.Count==0 || Saved.Count!=Original.Count)
                throw new InvalidDataException("Unexpected device or actions.");
            foreach(var kv in Original) Check(kv.Key,kv.Value);
            foreach(var kv in Saved) Check(kv.Key,kv.Value);
            Rows=Copy(Saved);
        }
        public void Accept()
        {
            source=Encode();
            Saved=Copy(Rows);
        }
        public bool Custom => Rows.Any(r=>!r.Value.SequenceEqual(Original[r.Key]));
        public int Pending => Rows.Count(r=>!r.Value.SequenceEqual(Saved[r.Key]));
        public IEnumerable<string> Keys(string map) => Rows.Keys.Where(k=>Names.Section(k)==map);
        public IEnumerable<string> Maps => Names.Groups.Where(m=>Keys(m).Any());
        public override string ToString() => Names.Title(Id);
        public static bool Optional(string k)
        {
            return new[]{"Lane3Alt","Tilt","Whammy","SpeedUp","SpeedDown","ResetSection","JumpUp","JumpDown","JumpStart","JumpEnd","HoldToJump"}.Contains(Names.Part(k));
        }
        public void Check(string key,string[] paths)
        {
            if(!Original.ContainsKey(key) || paths==null || paths.Length>128 ||
                paths.Distinct().Count()!=paths.Length || paths.Any(x=>!Choices.Contains(x)))
                throw new InvalidDataException("Invalid or repeated input for "+Id+" / "+key+".");
            if(paths.Length==0 && !Optional(key)) throw new InvalidDataException(Names.Action(key)+" needs at least one input. Use Replace to change it.");
        }
        public void Set(string key,params string[] paths) { Check(key,paths); Rows[key]=(string[])paths.Clone(); }
        static JsonNode Clone(JsonNode node) => JsonNode.Parse(node.ToJsonString(Json));
        static bool Axis(string path) => path.EndsWith("/x") || path.EndsWith("/y") || path.EndsWith("/tilt");
        static JsonNode Replacement(string key,string path,JsonArray active,JsonArray original)
        {
            // A structured binding may carry interactions, processors or other native fields.
            var retained=active.Concat(original).FirstOrDefault(node=>PathOf(node)==path);
            if(retained!=null) return Clone(retained);
            if(Axis(path) && Names.Part(key) is "Tilt" or "Whammy")
            {
                var template=original.Concat(active).OfType<JsonObject>().FirstOrDefault(node=>Axis(PathOf(node)));
                if(template!=null)
                {
                    var updated=Clone(template).AsObject();
                    updated["Path"]=path;
                    return updated;
                }
                if(Names.Part(key)=="Tilt")
                    return new JsonObject {["Path"]=path,["Processors"]="AbsoluteValue"};
            }
            return JsonValue.Create(path);
        }
        public string Encode()
        {
            var root=ReadDocument(source);
            var bindings=Bindings(root,Id,out _);
            foreach(var kv in Rows)
            {
                Check(kv.Key,kv.Value);
                if(kv.Value.SequenceEqual(Saved[kv.Key])) continue;
                var original=stock[kv.Key].AsArray();
                var active=bindings[kv.Key].AsArray();
                bindings[kv.Key]=kv.Value.SequenceEqual(Original[kv.Key]) ? Clone(original) :
                    new JsonArray(kv.Value.Select(path=>Replacement(kv.Key,path,active,original)).ToArray());
            }
            return root.ToJsonString(Json);
        }
        public IEnumerable<string> Conflicts(string map)
        {
            var used=new Dictionary<string,string>();
            foreach(string k in Keys(map))
            {
                foreach(string p in Rows[k])
                {
                    if(used.TryGetValue(p,out var prior))
                    {
                        // The stock game deliberately shares some power and practice inputs.
                        if(Original[prior].Contains(p) && Original[k].Contains(p)) continue;
                        yield return Names.Input(p)+" — "+Names.Action(prior)+" and "+Names.Action(k);
                    }
                    else used[p]=k;
                    if(map!=Names.Menu && Rows.ContainsKey("Menu/Start") && Rows["Menu/Start"].Contains(p))
                        yield return Names.Input(p)+" — "+Names.Action(k)+" and Pause";
                }
            }
        }
    }
}
