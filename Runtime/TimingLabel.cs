using System;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TourKeys;

// Quickplay's original ScrollingText mask extends behind the buttons.
// Keep its label stationary and give just the device name a smaller mask.
internal sealed class TimingLabel
{
    const string Caption = "Timing ·";
    const float Pause = 1.1f, Speed = 38f;
    static readonly TimingLabel[] rows = new TimingLabel[4];
    static bool running;
    readonly TMP_Text prefix, text;
    readonly RectTransform window, line;
    readonly RectMask2D mask;
    float travel, started;
    bool visible;

    static RectTransform Child(Transform parent, string name)
    {
        var obj = new GameObject(name, new Il2CppSystem.Type[] { Il2CppType.Of<RectTransform>() });
        obj.layer = parent.gameObject.layer;
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    TimingLabel(TMP_Text label, SliderField slider)
    {
        // The native label can still run Start after the panel opens. Only
        // this caption has been replaced, so leave the value's styling alone.
        var localize = label.GetComponent<LocalizeText>();
        if (localize) localize.enabled = false;
        var scroller = label.GetComponent<ScrollingButtonText>();
        if (scroller) scroller.enabled = false;
        prefix = label;
        prefix.richText = false;
        prefix.textWrappingMode = TextWrappingModes.NoWrap;
        prefix.enableAutoSizing = false;
        prefix.fontSize = 17;
        prefix.text = Caption;

        var root = slider.GetComponent<RectTransform>();
        var up = root.Find("Up").GetComponent<RectTransform>();
        var down = root.Find("Down").GetComponent<RectTransform>();
        window = Child(root, "Timing name");
        mask = window.gameObject.AddComponent<RectMask2D>();
        window.anchorMin = Vector2.zero;
        window.anchorMax = Vector2.one;
        // Both buttons are right-anchored. Leave room for their outer glow too.
        window.offsetMax = new Vector2(Math.Min(up.offsetMin.x, down.offsetMin.x) - 9, 0);

        line = Child(window, "Device name");
        line.anchorMin = Vector2.zero;
        line.anchorMax = Vector2.one;
        line.pivot = new Vector2(0, .5f);
        text = line.gameObject.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.maskable = true;
        text.font = prefix.font;
        text.fontSharedMaterial = prefix.fontSharedMaterial;
        text.fontSize = prefix.fontSize;
        text.fontStyle = prefix.fontStyle;
        text.characterSpacing = prefix.characterSpacing;
        text.alignment = TextAlignmentOptions.Left;
        text.richText = false;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    internal static void Show(int index, TMP_Text label, SliderField slider, string name)
    {
        var row = rows[index];
        if (row == null || !row.prefix || !row.text || row.prefix.Pointer != label.Pointer)
            rows[index] = row = new TimingLabel(label, slider);
        if (string.IsNullOrWhiteSpace(name)) name = "Player";
        row.text.color = label.color;
        bool changed = !row.visible || row.text.text != name;
        if (changed) row.text.text = name;
        row.Layout(changed);
        row.visible = running = true;
    }

    void Layout(bool reset)
    {
        // World-space bounds are unreliable while Quickplay animates in.
        // TMP's local preferred width already includes the left margin.
        if (prefix.text != Caption) prefix.text = Caption;
        float start = prefix.preferredWidth + 5;
        if (Math.Abs(window.offsetMin.x - start) > .01f)
            window.offsetMin = new Vector2(start, 0);
        float width = window.rect.width;
        float overflow = width > 0 ? Math.Max(0, text.preferredWidth - width) : 0;
        if (!reset && Mathf.Approximately(travel, overflow)) return;
        travel = overflow;
        // Stretch to fill the mask even before layout has settled, adding
        // only the width needed to scroll a long name.
        line.sizeDelta = new Vector2(travel, 0);
        line.anchoredPosition = Vector2.zero;
        mask.padding = travel > 0 ? new Vector4(-2, 0, -2, 0) : Vector4.zero;
        mask.softness = travel > 0 ? new Vector2Int(9, 0) : Vector2Int.zero;
        started = Time.unscaledTime;
    }

    internal static void Tick()
    {
        if (!running) return;
        running = false;
        foreach (var row in rows)
        {
            if (row == null || !row.visible) continue;
            if (!row.prefix || !row.prefix.isActiveAndEnabled || !row.text)
            {
                row.visible = false;
                continue;
            }
            running = true;
            row.Layout(false);
            if (row.text.color != row.prefix.color) row.text.color = row.prefix.color;
            if (row.travel <= 0) continue;
            // Hold both ends so the first and last characters can be read.
            float duration = Math.Max(.65f, row.travel / Speed);
            float elapsed = Math.Max(0, Time.unscaledTime - row.started - Pause / 2);
            float phase = Mathf.PingPong(elapsed, duration + Pause);
            float t = Mathf.Clamp01((phase - Pause / 2) / duration);
            row.line.anchoredPosition = new Vector2(-row.travel * t, 0);
        }
    }
}
