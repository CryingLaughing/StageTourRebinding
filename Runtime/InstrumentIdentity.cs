using System;
using System.Security.Cryptography;
using System.Text.Json;
using UnityEngine.InputSystem;

namespace TourKeys;

// The live Unity device is authoritative during a connection. Only a digest of
// the stable, reported description may be used to find it after reconnection.
internal static class InstrumentIdentity
{
    static string Family(string layout)
    {
        if (string.IsNullOrEmpty(layout)) return null;
        bool Is(string parent) => layout == parent || InputSystem.IsFirstLayoutBasedOnSecond(layout, parent);
        if (Is("Keyboard")) return "Keyboard";
        if (Is("MidiDevice")) return "MIDI Drums";
        if (Is("FiveFretGuitar")) return "Guitar";
        if (Is("FourLaneDrumkit")) return "Drum Kit";
        if (Is("Gamepad")) return "Controller";
        return null;
    }

    static string Clean(string text) => text?.Trim().ToUpperInvariant() ?? "";

    static string Serial(string value)
    {
        string serial = Clean(value);
        if (serial is "" or "UNKNOWN" or "NONE" or "NULL" or "N/A" or "DEFAULT" or "NOT AVAILABLE") return "";
        foreach (char ch in serial)
            if (ch is not ('0' or '-' or ':' or ' ')) return serial;
        return "";
    }

    internal static string UniqueDevice(InputDevice device)
    {
        if(device==null || !device.added || Serial(device.description.serial).Length==0)return null;
        var key=Read(device).Key;
        if(string.IsNullOrEmpty(key))return null;
        foreach(var peer in InputSystem.devices)
            if(peer.Pointer!=device.Pointer && peer.layout==device.layout && Read(peer).Key==key)return null;
        return "device:"+key;
    }

    static string Field(JsonElement root, string property)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(property, out var value)) return "";
        return value.ValueKind switch
        {
            JsonValueKind.String => Clean(value.GetString()),
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
            _ => ""
        };
    }

    static string XInputLink(JsonElement root)
    {
        // XInputController.DeviceFlags.Wireless is the only connection bit.
        // Other flags can change without a change of transport.
        if (!int.TryParse(Field(root, "flags"), out var flags)) return "";
        return (flags & 2) != 0 ? "W" : "C";
    }

    internal static (string Family, string Key) Read(InputDevice device)
    {
        var layout = device.layout;
        string family = Family(layout);
        if (family == null) return default;
        var info = device.description;
        string api = Clean(info.interfaceName);
        string details = info.capabilities;
        JsonDocument capabilities = null;
        if (!string.IsNullOrWhiteSpace(details) && details.Length <= 131072)
        {
            try { capabilities = JsonDocument.Parse(details); }
            catch (JsonException) { } // A driver may return non-JSON capabilities.
        }
        using (capabilities)
        {
            var root = capabilities?.RootElement ?? default;
            // Never infer a physical transport from HID or XInput. Ignore
            // transient user indices and runtime-generated device names.
            var fields = new[]
            {
                Clean(layout), api, Clean(info.manufacturer), Clean(info.product),
                Field(root, "vendorId"), Field(root, "productId"), Field(root, "subType"),
                Field(root, "transport"), Field(root, "connectionType"), Field(root, "busType"),
                api == "XINPUT" ? XInputLink(root) : Field(root, "wireless"),
                family == "MIDI Drums" ? Field(root, "channel") : "",
                Serial(info.serial)
            };
            return (family, Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(fields))));
        }
    }
}
