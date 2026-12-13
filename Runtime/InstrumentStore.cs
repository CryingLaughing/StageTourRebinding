using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TourKeys;

internal static class InstrumentStore
{
    const int Limit = 256;
    const int NameLimit = 32;
    static readonly ProfileFile<Profile> file = new(Path.Combine(Paths.ConfigPath, "StageTourRebinding", "Instruments.json"));
    static readonly StringComparer names = StringComparer.OrdinalIgnoreCase;
    static readonly Dictionary<IntPtr, Connection> active = new();
    static Profile profile;
    static bool readOnly, dirty;

    sealed class Profile
    {
        public int Version { get; set; }
        public List<Entry> Instruments { get; set; }
    }

    sealed class Entry
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public int? Milliseconds { get; set; }
    }

    sealed class Connection
    {
        internal string Family, Key;
        internal int DeviceId;
        internal Entry Selected;
        internal int? Shared;
        internal bool Conflict;
        // Never carry a manual match across a disconnect, even if Unity
        // recycles the same InputDevice object.
        internal bool Confirmed;
    }

    static bool ValidName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= NameLimit && name == name.Trim() &&
        !name.Any(c => c is '<' or '>' || char.IsControl(c) ||
            char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Format or
                System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.ParagraphSeparator);

    static void Validate(Profile data)
    {
        if (data.Version != 1 || data.Instruments == null || data.Instruments.Count > Limit)
            throw new InvalidDataException("Unsupported instrument file.");
        var seen = new HashSet<string>(names);
        foreach (var row in data.Instruments)
            if (row?.Key?.Length != 64 || row.Key.Any(c => c is not (>= '0' and <= '9' or >= 'A' and <= 'F')) ||
                !ValidName(row.Name) || !seen.Add(row.Name) || row.Milliseconds is < 0 or > 999)
                throw new InvalidDataException("Invalid instrument or calibration.");
    }

    static void Load()
    {
        if (profile != null) return;
        try
        {
            profile = file.Load(Validate, _ => Debug.LogWarning("Rebinding: restored Instruments.json from its backup."));
        }
        catch (Exception)
        {
            readOnly = true;
            Debug.LogWarning("Rebinding: could not read Instruments.json. Using game calibration and leaving the files untouched.");
        }
        profile ??= new Profile { Version = 1, Instruments = new() };
    }

    static void Save()
    {
        try
        {
            file.Save(profile, Validate, () => { }, () => { });
            dirty = false;
        }
        catch (Exception e)
        {
            throw new InvalidOperationException("Could not save Instruments.json. Check the config folder and available space.", e);
        }
    }

    static string NextName(string family)
    {
        for (int n = 1; ; ++n)
        {
            string name = n == 1 && family == "Keyboard" ? family : family + " " + n;
            if (!profile.Instruments.Any(row => names.Equals(row.Name, name))) return name;
        }
    }

    // Repeated keys are intentional. Keeping all entries even while unplugged
    // remembers a collision, including two units reporting the same serial.
    static void Resolve(List<Connection> peers)
    {
        var first = peers[0];
        foreach (var peer in peers)
        {
            peer.Shared = null;
            peer.Conflict = false;
        }
        var rows = profile.Instruments.FindAll(row => row.Key == first.Key);
        bool fresh = rows.Count == 0;
        while (rows.Count < peers.Count && profile.Instruments.Count < Limit)
        {
            var row = new Entry { Key = first.Key, Name = NextName(first.Family) };
            rows.Add(row);
            profile.Instruments.Add(row);
            dirty = true;
        }
        if (rows.Count < peers.Count)
        {
            foreach (var peer in peers) if (!peer.Confirmed) peer.Selected = null;
            return;
        }
        if (fresh)
        {
            // No stored timing exists yet, so the first set can be given
            // distinct names and calibrated immediately.
            for (int i = 0; i < peers.Count; ++i)
            {
                peers[i].Selected = rows[i];
                peers[i].Confirmed = true;
            }
            return;
        }
        if (rows.Count == 1)
        {
            first.Selected = rows[0];
            return;
        }
        // Invalidate a tentative single-unit restore if a second matching
        // device appears. A confirmed, still-connected unit keeps its choice.
        foreach (var peer in peers)
        {
            if (peer.Confirmed) rows.Remove(peer.Selected);
            else peer.Selected = null;
        }
        if (rows.Count == 1 && peers.Count(p => p.Selected == null) == 1)
        {
            var last = peers.First(p => p.Selected == null);
            last.Selected = rows[0];
            last.Confirmed = true;
            return;
        }
        // Matching a name is optional when every remaining choice gives
        // exactly the same result. A native fallback differs from 0 ms.
        if (rows.Count == 0) return;
        int? common = rows[0].Milliseconds;
        bool conflict = rows.Any(row => row.Milliseconds != common);
        foreach (var peer in peers)
        {
            if (peer.Selected != null) continue;
            peer.Conflict = conflict;
            if (!conflict) peer.Shared = common;
        }
    }

    internal static void Refresh()
    {
        Load();
        try
        {
            var devices = InputSystem.devices;
            var next = new Dictionary<IntPtr, Connection>();
            for (int i = 0; i < devices.Count; ++i)
            {
                var device = devices[i];
                if (device == null || !device.added) continue;
                var (family, key) = InstrumentIdentity.Read(device);
                if (key == null) continue;
                if (!active.TryGetValue(device.Pointer, out var slot) || slot.DeviceId != device.deviceId || slot.Key != key)
                    slot = new Connection { DeviceId = device.deviceId, Key = key, Family = family };
                next[device.Pointer] = slot;
            }
            active.Clear();
            foreach (var group in next.Values.GroupBy(d => d.Key)) Resolve(group.ToList());
            foreach (var pair in next) active.Add(pair.Key, pair.Value);
        }
        catch (Exception e)
        {
            active.Clear();
            Debug.LogWarning("Rebinding: instrument detection failed. Using game calibration. " + e.GetType().Name);
            return;
        }
        if (!dirty || readOnly) return;
        try { Save(); }
        catch (InvalidOperationException e) { Debug.LogWarning("Rebinding: " + e.Message); }
    }

    internal static void Lost(InputDevice device)
    {
        if (device == null) return;
        try { active.Remove(device.Pointer); }
        catch (Exception) { } // Unity may already have collected the wrapper.
    }

    static Connection Find(InputDevice device)
    {
        if (device == null) return null;
        try { return active.TryGetValue(device.Pointer, out var slot) ? slot : null; }
        catch (Exception) { return null; }
    }

    // Gameplay lookups only touch the managed pointer and the live map.
    internal static int? Offset(InputDevice device)
    {
        var slot = Find(device);
        return slot?.Selected?.Milliseconds ?? slot?.Shared;
    }

    internal static bool Known(InputDevice device) => Find(device) != null;
    internal static bool NeedsMatch(InputDevice device) => Find(device)?.Conflict == true;

    internal static string Name(InputDevice device)
    {
        var slot = Find(device);
        return slot?.Selected?.Name ?? slot?.Family;
    }

    static bool Available(Entry row, Connection slot) =>
        row.Key == slot.Key && !active.Values.Any(peer => peer.Selected == row);

    internal static string[] Candidates(InputDevice device)
    {
        var slot = Find(device);
        if (slot == null || slot.Selected != null || readOnly) return Array.Empty<string>();
        return profile.Instruments.Where(row => Available(row, slot)).Select(row => row.Name).ToArray();
    }

    static Connection Require(InputDevice device)
    {
        if (readOnly) throw new InvalidOperationException("Instruments.json could not be read. Check the file and its backup.");
        return Find(device) ?? throw new InvalidOperationException("This instrument is no longer connected.");
    }

    internal static void Match(InputDevice device, string savedName)
    {
        var slot = Require(device);
        if (slot.Selected != null) throw new InvalidOperationException("This instrument is already matched.");
        var row = profile.Instruments.Find(r => names.Equals(r.Name, savedName) && Available(r, slot)) ??
            throw new InvalidOperationException("That saved instrument is no longer available.");
        slot.Selected = row;
        slot.Confirmed = true;
        Resolve(active.Values.Where(peer => peer.Key == slot.Key).ToList());
    }

    static void Change(InputDevice device, Action<Entry> edit)
    {
        var slot = Require(device);
        var row = slot.Selected ?? throw new InvalidOperationException("Choose a saved instrument first.");
        var name = row.Name;
        var ms = row.Milliseconds;
        try
        {
            edit(row);
            if (dirty || name != row.Name || ms != row.Milliseconds) Save();
            slot.Confirmed = true;
        }
        catch
        {
            row.Name = name;
            row.Milliseconds = ms;
            throw;
        }
    }

    internal static void Rename(InputDevice device, string name)
    {
        name = name?.Trim();
        if (!ValidName(name)) throw new ArgumentException("Enter a name of 1–32 characters without markup or line breaks.");
        Change(device, row =>
        {
            if (profile.Instruments.Any(other => other != row && names.Equals(other.Name, name)))
                throw new ArgumentException("Another instrument already uses that name.");
            row.Name = name;
        });
    }

    internal static void SetOffset(InputDevice device, int? ms)
    {
        if (ms is < 0 or > 999) throw new ArgumentException("Choose a calibration from 0 to 999 ms.");
        Change(device, row => row.Milliseconds = ms);
    }
}
