using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common;
using RebirthClient.Common.Input.Actions;
using RebirthClient.Common.Input.Bindings;
using UnityEngine.InputSystem;
using Manager = RebirthClient.Common.Input.InputManager;
using NativeRow = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<RebirthClient.Common.Input.Bindings.PlayerBinding>;
using MapRows = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.InputSystem.InputBinding>;

namespace TourKeys
{
    // All calls run on Unity's main thread. Keep the game's existing action
    // instances, device filters, callbacks and action maps intact.
    internal static class Engine
    {
        static readonly Dictionary<string,string> Originals = new();
        static IntPtr owner;

        static Manager Ready()
        {
            var input = GlobalVariables.Input;
            if(input?.DefaultActions?.Asset == null || input._defaultBindings?.Schemes == null)
                throw new InvalidOperationException("Waiting for Stage Tour's control schemes.");
            return input;
        }

        static IEnumerable<PlayerControlScheme> Builtins(Manager input)
        {
            foreach(var scheme in input._defaultBindings.Schemes)
                if(scheme != null && Names.Titles.ContainsKey(scheme.DisplayName))
                    yield return scheme;
        }

        static string Document(Manager input, PlayerControlScheme source)
        {
            var bindings = new JsonObject();
            var entries = source.Bindings;
            foreach(var map in input.DefaultActions.Asset.m_ActionMaps)
            {
                if(!Names.Groups.Contains(map.name)) continue;
                foreach(var action in map.m_Actions)
                {
                    string key = map.name + "/" + action.name;
                    if(!entries.ContainsKey(key)) continue;
                    var row = new JsonArray();
                    foreach(var b in entries[key])
                    {
                        if(b.IsComposite || b.IsPartOfComposite)
                            throw new InvalidOperationException("Unsupported composite on " + key);
                        if(string.IsNullOrEmpty(b.Interactions) && string.IsNullOrEmpty(b.Processors)
                           && string.IsNullOrEmpty(b.Name)) row.Add(b.Path);
                        else row.Add(new JsonObject {
                            ["Path"]=b.Path, ["Name"]=b.Name,
                            ["Interactions"]=b.Interactions, ["Processors"]=b.Processors
                        });
                    }
                    bindings[key] = row;
                }
            }
            var control = new JsonObject {
                ["DisplayName"]=source.DisplayName, ["GroupName"]=source.GroupName,
                ["DevicePath"]=source.DevicePath, ["Bindings"]=bindings
            };
            return new JsonObject { ["Version"]=1, ["Schemes"]=new JsonArray(control) }.ToJsonString(Scheme.Json);
        }

        internal static Layouts Load()
        {
            var input = Ready();
            if(owner != input.Pointer)
            {
                Originals.Clear();
                owner = input.Pointer;
            }
            var layouts = new List<Scheme>();
            foreach(var native in Builtins(input))
            {
                string id = native.DisplayName;
                string current = Document(input, native);
                Originals.TryAdd(id, current);
                layouts.Add(new Scheme(id, Originals[id], current));
            }
            if(layouts.Count == 0)
                throw new InvalidOperationException("No supported Stage Tour control schemes loaded.");
            return new Layouts(layouts);
        }

        static NativeRow NativeBindings(JsonArray row)
        {
            var result = new NativeRow(row.Count);
            for(int i=0; i<row.Count; ++i)
            {
                var item = row[i];
                result[i] = item is JsonObject obj ? new PlayerBinding {
                    Path = (string)obj["Path"], Name = (string)obj["Name"],
                    Processors = (string)obj["Processors"], Interactions = (string)obj["Interactions"]
                } : new PlayerBinding { Path = (string)item };
            }
            return result;
        }

        sealed class Change
        {
            internal PlayerControlScheme Source;
            internal string Key, Group;
            internal NativeRow Before, After;
            internal void Set(bool restore) => Source.Bindings[Key] = restore ? Before : After;
        }

        static List<Change> Changes(Manager input, Layouts layouts)
        {
            var native = Builtins(input).ToDictionary(s=>s.DisplayName);
            var changes = new List<Change>();
            foreach(var scheme in layouts.Schemes)
            {
                var source = native[scheme.Id];
                JsonObject encoded = null;
                foreach(var entry in scheme.Rows)
                {
                    var before = source.Bindings[entry.Key];
                    if(before.Select(b=>b.Path).SequenceEqual(entry.Value)) continue;
                    encoded ??= JsonNode.Parse(scheme.Encode())["Schemes"][0]["Bindings"].AsObject();
                    changes.Add(new Change {
                        Source=source, Group=source.GroupName, Key=entry.Key, Before=before,
                        After=NativeBindings(encoded[entry.Key].AsArray())
                    });
                }
            }
            return changes;
        }

        // A Unity binding can belong to multiple schemes. Split only the
        // selected group and keep unrelated groups and composite parts intact.
        static MapRows Edit(InputActionMap map, Change[] edits, bool requireMatches)
        {
            var rows = new List<InputBinding>();
            var handled = new HashSet<Change>();
            void Add(Change edit, string action)
            {
                if(!handled.Add(edit)) return;
                foreach(var item in edit.After)
                {
                    var binding = new InputBinding(item.Path, action, edit.Group,
                        item.Processors, item.Interactions, item.Name);
                    binding.GenerateId();
                    rows.Add(binding);
                }
            }
            foreach(var binding in map.m_Bindings)
            {
                var groups = (binding.groups ?? "").Split(';').ToList();
                string action = binding.action;
                if(!string.IsNullOrEmpty(action) && action[0]=='{')
                    action = map.FindAction(action, true).name;
                string key = map.name + "/" + action;
                bool touched = false;
                foreach(var edit in edits)
                {
                    if(edit.Key != key || !groups.Remove(edit.Group)) continue;
                    if(binding.isComposite || binding.isPartOfComposite)
                        throw new InvalidOperationException("Cannot replace a composite on " + key);
                    touched = true;
                    Add(edit, binding.action);
                }
                if(!touched) rows.Add(binding);
                else if(groups.Count > 0)
                {
                    // IL2CPP boxes a copy when indexing the native struct array.
                    binding.groups = string.Join(";",groups);
                    rows.Add(binding);
                }
            }
            foreach(var edit in edits)
            {
                if(requireMatches && edit.Before.Length > 0 && !handled.Contains(edit))
                    throw new InvalidOperationException("Missing live binding for " + edit.Group + " / " + edit.Key);
                Add(edit,Names.Part(edit.Key));
            }
            return new MapRows(rows.ToArray());
        }

        static IEnumerable<PlayerActions> ActionSets(Manager manager)
        {
            yield return manager.DefaultActions;
            yield return manager._unassignedInputs?._actions;
            var slots = manager._playerInputs;
            if(slots == null) yield break;
            foreach(var slot in slots)
            {
                if(slot == null) continue;
                foreach(var player in new[]{slot.Item1,slot.Item2})
                {
                    if(player == null) continue;
                    if(player._gameplayInputHandler != null)
                        throw new InvalidOperationException("Return to a menu before applying controls.");
                    yield return player._actions;
                }
            }
        }

        sealed class Update
        {
            readonly PlayerActions actions;
            readonly List<InputAction> enabled = new();
            readonly List<(InputActionMap map, MapRows before, MapRows after)> maps = new();

            internal Update(PlayerActions target, List<Change> edits, bool primary)
            {
                actions = target;
                foreach(var map in target.Asset.m_ActionMaps)
                {
                    foreach(var action in map.m_Actions)
                        if(action.enabled) enabled.Add(action);
                    var matching = edits.Where(e=>Names.Section(e.Key)==map.name).ToArray();
                    if(matching.Length != 0)
                        maps.Add((map, map.m_Bindings, Edit(map, matching, primary)));
                }
                if(primary && maps.Count != edits.Select(e=>Names.Section(e.Key)).Distinct().Count())
                    throw new InvalidOperationException("An expected input action map is missing.");
            }

            internal void Set(bool restore)
            {
                var asset = actions.Asset;
                asset.Disable();
                try
                {
                    foreach(var entry in maps)
                    {
                        entry.map.m_Bindings = restore ? entry.before : entry.after;
                        entry.map.OnBindingModified();
                    }
                    asset.ResolveBindingsIfNecessary();
                    if(actions.CurrentDevice != null && actions.CurrentScheme?.HasValue == true)
                    {
                        actions.UpdateAvailableMappings();
                        actions.UpdateControlGlyphs();
                    }
                }
                finally
                {
                    foreach(var action in enabled) action.Enable();
                }
            }
        }

        internal static void Apply(Layouts layouts)
        {
            var manager = Ready();
            if(owner != manager.Pointer) throw new InvalidOperationException("Reload controls after an input reset.");
            var changes = Changes(manager, layouts);
            if(changes.Count == 0) return;
            var updates = ActionSets(manager).Where(a=>a?.Asset != null)
                .GroupBy(a=>a.Asset.Pointer).Select((g,i)=>new Update(g.First(),changes,i==0)).ToList();
            string json = manager._defaultActionsJson;
            int changed = 0, applied = 0;
            try
            {
                foreach(var change in changes)
                {
                    change.Set(false);
                    ++changed;
                }
                foreach(var update in updates)
                {
                    ++applied;
                    update.Set(false);
                }
                // Update a populated cache for new players. Leave an empty
                // action template alone so bindings are not applied twice.
                if(json != null && changes.Any(c=>json.Contains(c.Group)))
                    manager._defaultActionsJson = manager.DefaultActions.Asset.ToJson();
            }
            catch(Exception error)
            {
                var errors = new List<Exception>{error};
                void Restore(Action restore)
                {
                    try { restore(); }
                    catch(Exception failure) { errors.Add(failure); }
                }
                Restore(()=>manager._defaultActionsJson = json);
                for(int i=changed-1; i>=0; --i) Restore(()=>changes[i].Set(true));
                for(int i=applied-1; i>=0; --i) Restore(()=>updates[i].Set(true));
                if(errors.Count > 1)
                    throw new AggregateException("Controls could not be restored fully. Restart Stage Tour.", errors);
                throw;
            }
        }
    }
}
