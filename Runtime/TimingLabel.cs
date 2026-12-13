using System;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TourKeys;

// Quickplay's original ScrollingText mask extends behind the buttons.
// Keep its label stationary and give just the device name a smaller mask.
internal sealed class TimingLabel
{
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
        prefix = label;
        prefix.richText = false;
        prefix.textWrappingMode = TextWrappingModes.NoWrap;
        prefix.enableAutoSizing = false;
        prefix.fontSize = 17;
        prefix.text = "Timing ·";
        prefix.ForceMeshUpdate();

        var root = slider.GetComponent<RectTransform>();
        var up = root.Find("Up").GetComponent<RectTransform>();
        var down = root.Find("Down").GetComponent<RectTransform>();
        window = Child(root, "Timing name");
        mask = window.gameObject.AddComponent<RectMask2D>();
        window.anchorMin = Vector2.zero;
        window.anchorMax = Vector2.one;
        float end = root.InverseTransformPoint(prefix.transform.TransformPoint(prefix.textBounds.max)).x;
        window.offsetMin = new Vector2(end - root.rect.xMin + 5, 0);
        // Both buttons are right-anchored. Leave room for their outer glow too.
        window.offsetMax = new Vector2(Math.Min(up.offsetMin.x, down.offsetMin.x) - 9, 0);

        line = Child(window, "Device name");
        line.anchorMin = Vector2.zero;
        line.anchorMax = new Vector2(0, 1);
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
        if (row == null || !row.prefix || row.prefix.Pointer != label.Pointer)
            rows[index] = row = new TimingLabel(label, slider);
        row.prefix.text = "Timing ·";
        row.text.color = label.color;
        if (!row.visible || row.text.text != name)
        {
            row.text.text = name;
            float width = row.text.preferredWidth;
            row.line.sizeDelta = new Vector2(width, 0);
            row.line.anchoredPosition = Vector2.zero;
            row.travel = Math.Max(0, width - row.window.rect.width);
            // Feather the moving edges in the gap outside the text. Keep
            // the first and last letters fully visible during each pause.
            row.mask.padding = row.travel > 0 ? new Vector4(-2, 0, -2, 0) : Vector4.zero;
            row.mask.softness = row.travel > 0 ? new Vector2Int(9, 0) : Vector2Int.zero;
            row.started = Time.unscaledTime;
        }
        row.visible = running = true;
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
