using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using BepInEx;
using RebirthClient.Common.Input.Bindings;
using RebirthClient.Common.Localization;
using UnityEngine;
using Manager = RebirthClient.Common.Input.InputManager;

namespace TourKeys;

// Version 1.0 stored only differences from each preset. Reconstitute those
// differences as independent native copies. Never patch a built-in scheme.
internal static class LegacyProfiles
{
    internal static Scheme[] Import(Manager manager, ProfileFile<Scheme[]> file, Action<Scheme[]> validate)
    {
        string folder = Path.Combine(Paths.ConfigPath, "StageTourRebinding");
        string destination = Path.Combine(folder, "Schemes.json");
        if (File.Exists(destination) || File.Exists(destination + ".bak")) return null;

        var imported = Array.Empty<Scheme>();
        for (int slot = 0; slot <= 3; slot++)
        {
            string path = Path.Combine(folder, slot == 0 ? "Active.json" : $"Layout{slot}.json");
            if (!File.Exists(path)) continue;
            try
            {
                var next = imported.Concat(Read(manager, path, slot)).ToArray();
                validate(next);
                if (Encoding.UTF8.GetByteCount(file.Encode(next)) > 2097152)
                    throw new InvalidDataException("Converted profile is too large.");
                imported = next;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Rebinding: skipped {Path.GetFileName(path)}. {e.Message}");
            }
        }
        if (imported.Length == 0) return null;

        // The final move cannot replace a new profile created by another
        // process. An empty native array is authoritative after a deletion.
        string stage = destination + "." + Guid.NewGuid().ToString("N") + ".import";
        try
        {
            new ProfileFile<Scheme[]>(stage).Save(imported, validate, () => {}, () => {});
            if (File.Exists(destination + ".bak")) throw new IOException("A native backup appeared during import.");
            File.Move(stage, destination);
            Debug.Log($"Rebinding: imported {imported.Length} legacy layouts. Select an imported scheme in Controls.");
            return imported;
        }
        finally { if (File.Exists(stage)) File.Delete(stage); }
    }

    // ToDictionary rejects duplicate fields at every object level.
    private static Dictionary<string, JsonElement> Fields(JsonElement obj) =>
        obj.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

    private static IEnumerable<Scheme> Read(Manager manager, string path, int slot)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 524288) throw new InvalidDataException("Legacy profile is too large.");
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 16 });
        var root = Fields(doc.RootElement);
        string format = root["Format"].GetString();
        var edits = Fields(root["Layouts"]);
        var bases = manager._defaultBindings.Schemes.Where(s => !Scheme.Custom(s.GroupName))
            .ToDictionary(s => s.DisplayName, StringComparer.Ordinal);
        var targets = new Dictionary<string, PlayerControlScheme>(StringComparer.Ordinal);
        foreach (var key in edits.Keys)
            if (bases.TryGetValue(key, out var source)) targets.Add(key, source);

        // Later preview builds also wrote named copies with compact GUIDs.
        if (format == "TourKeys/2" && root.Count == 3 && root["Users"].GetArrayLength() <= 16)
        {
            var groups = new HashSet<Guid>();
            foreach (var item in root["Users"].EnumerateArray())
            {
                var user = Fields(item);
                string label = user["Label"].GetString();
                string group = user["Group"].GetString();
                if (user.Count != 3 || string.IsNullOrWhiteSpace(label) || label.Length > 24 || label.Trim() != label ||
                    label.Any(c => !char.IsLetterOrDigit(c) && !" ._-+#'()".Contains(c)) ||
                    group == null || !group.StartsWith("custom-", StringComparison.Ordinal) ||
                    !Guid.TryParseExact(group.Substring(7), "N", out var id) || id == Guid.Empty || !groups.Add(id))
                    throw new InvalidDataException("Invalid legacy scheme.");
                targets.Add("RM · " + label, bases[user["BaseId"].GetString()]);
            }
        }
        else if (format != "TourKeys/1" || root.Count != 2)
            throw new InvalidDataException("Unsupported legacy format.");

        if (edits.Keys.Any(key => !targets.ContainsKey(key)))
            throw new InvalidDataException("Unknown legacy preset.");
        foreach (var pair in targets)
        {
            string label = pair.Key;
            if (label.StartsWith("RM · ", StringComparison.Ordinal)) label = label.Substring(5);
            else if (LocalizationManager.TryGetLocalizedKey("Input.ControlScheme." + pair.Key, out string name) &&
                     !string.IsNullOrWhiteSpace(name)) label = name;
            var source = pair.Value;
            var copy = new Scheme
            {
                Name = (slot == 0 ? "Imported · " : $"Layout {slot} · ") + label,
                Group = "custom-" + Guid.NewGuid().ToString("D"),
                Original = source.GroupName,
                Device = source.DevicePath
            };
            var changes = edits.TryGetValue(pair.Key, out var layout) ? Fields(layout) : new Dictionary<string, JsonElement>();
            var allowed = AllowedPaths(copy.Device);
            foreach (var map in manager.DefaultActions.Asset.m_ActionMaps)
            {
                if (map.name == "Settings") continue;
                foreach (var action in map.m_Actions)
                {
                    string key = map.name + "/" + action.name;
                    if (!source.Bindings.ContainsKey(key)) continue;
                    var rows = source.Bindings[key].Select(b => new Scheme.Stroke
                    {
                        Path = b.Path, Name = b.Name, Processors = b.Processors, Interactions = b.Interactions,
                        Composite = b.IsComposite, Part = b.IsPartOfComposite
                    }).ToList();
                    if (changes.Remove(key, out var changed))
                    {
                        var paths = changed.EnumerateArray().Select(p => p.GetString()).ToArray();
                        bool optional = action.name is "Lane3Alt" or "Tilt" or "Whammy" or "SpeedUp" or "SpeedDown"
                            or "ResetSection" or "JumpUp" or "JumpDown" or "JumpStart" or "JumpEnd" or "HoldToJump";
                        if ((!optional && paths.Length == 0) || paths.Length > 128 ||
                            paths.Distinct().Count() != paths.Length || paths.Any(p => !allowed.Contains(p)))
                            throw new InvalidDataException("Invalid control in " + key);
                        rows = paths.Select(p => Stroke(rows, action.name, p)).ToList();
                    }
                    copy.Actions.Add(key, rows);
                }
            }
            if (changes.Count != 0) throw new InvalidDataException("Unknown action in legacy layout.");
            yield return copy;
        }
    }

    private static Scheme.Stroke Stroke(List<Scheme.Stroke> stock, string action, string path)
    {
        static bool Axis(string p) => p.EndsWith("/x") || p.EndsWith("/y") || p.EndsWith("/tilt");
        var retained = stock.FirstOrDefault(row => row.Path == path);
        if (retained != null) return retained;
        if (action is "Tilt" or "Whammy" && Axis(path))
        {
            var axis = stock.FirstOrDefault(row => Axis(row.Path));
            return new Scheme.Stroke
            {
                Path = path, Name = axis?.Name, Interactions = axis?.Interactions,
                Processors = axis == null && action == "Tilt" ? "AbsoluteValue" : axis?.Processors
            };
        }
        return new Scheme.Stroke { Path = path };
    }

    // v1.0 allowed these controls even when the physical device was absent.
    private static HashSet<string> AllowedPaths(string device)
    {
        var options = new HashSet<string>(StringComparer.Ordinal);
        void Add(string names)
        {
            foreach (var n in names.Split(' ')) options.Add(device + "/" + n);
        }
        switch (device)
        {
            case "<Keyboard>":
                Add("a b c d e f g h i j k l m n o p q r s t u v w x y z 1 2 3 4 5 6 7 8 9 0");
                Add("space enter tab escape backspace upArrow downArrow leftArrow rightArrow leftShift rightShift leftCtrl rightCtrl leftAlt rightAlt alt");
                Add("backquote quote semicolon comma period slash backslash leftBracket rightBracket minus equals");
                Add("pageUp pageDown home end insert delete capsLock numLock scrollLock pause contextMenu");
                Add("numpad0 numpad1 numpad2 numpad3 numpad4 numpad5 numpad6 numpad7 numpad8 numpad9 numpadEnter numpadDivide numpadMultiply numpadPlus numpadMinus numpadPeriod numpadEquals");
                for (int i = 1; i <= 24; i++) Add("f" + i);
                break;
            case "<Gamepad>":
                Add("buttonSouth buttonEast buttonWest buttonNorth leftTrigger leftShoulder rightShoulder rightTrigger select start");
                Add("dpad/up dpad/down dpad/left dpad/right leftStickPress rightStickPress");
                foreach (var stick in new[] { "leftStick", "rightStick" })
                    foreach (var direction in new[] { "up", "down", "left", "right", "x", "y" })
                        Add(stick + "/" + direction);
                break;
            case "<MidiDevice>":
                for (int i = 0; i <= 127; i++) Add("note" + i.ToString("000"));
                Add("pitchBend");
                break;
            case "<FiveFretGuitar>":
                Add("greenFret redFret yellowFret blueFret orangeFret dpad/up dpad/down dpad/left dpad/right select start tilt whammy");
                foreach (var color in new[] { "Green", "Red", "Yellow", "Blue", "Orange" })
                {
                    options.Add("<RockBandGuitar>/solo" + color);
                    options.Add("<GuitarHeroGuitar>/touch" + color);
                }
                options.Add("<GuitarHeroGuitar>/spPedal");
                foreach (var direction in new[] { "up", "down", "left", "right" })
                    options.Add("<RiffmasterGuitar>/leftStick/" + direction);
                break;
            case "<FourLaneDrumkit>":
                Add("redPad yellowPad bluePad greenPad yellowCymbal blueCymbal greenCymbal kick1 kick2 buttonSouth buttonEast buttonWest buttonNorth dpad/up dpad/down dpad/left dpad/right select start");
                break;
            default:
                throw new InvalidDataException("Unknown legacy device.");
        }
        return options;
    }
}
