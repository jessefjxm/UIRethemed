using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// One row of an options category: its name on the left and the game's control on the right, drawn
/// the way the rest of the series draws a row. The listing patches call these, so every category the
/// game draws (including categories another mod adds) comes out looking like the series.
/// </summary>
internal static class OptionsRows
{
    public const float Height = 32f;

    public static bool Visible(Listing_Standard listing, Rect rect)
    {
        Rect? cached = listing.BoundingRectCached;
        return !cached.HasValue || rect.Overlaps(cached.Value);
    }

    public static void Hover(Rect rect)
    {
        if (Mouse.IsOver(rect))
        {
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.045f));
        }
    }

    public static void Label(Rect rect, string label, Color color)
    {
        Theme.LabelTruncated(new Rect(rect.x + 8f, rect.y, rect.width - 48f, rect.height), label, TextAnchor.MiddleLeft, color);
    }

    public static void Tip(Rect rect, string label, string tooltip)
    {
        if (!tooltip.NullOrEmpty() && Mouse.IsOver(rect))
        {
            CoreWidgets.Tip(rect, label, tooltip);
        }
    }

    public static bool Tick(Rect row, string label, bool on, bool enabled, string tooltip)
    {
        Rect tick = new Rect(row.xMax - 38f, Mathf.Round(row.center.y - 11f), 22f, 22f);
        bool? set = CoreWidgets.Tick(tick, label, on, Theme.HighlightGreen, enabled, false, false, -1f, label, tooltip);
        return set ?? on;
    }

    public static bool Button(Rect rect, string label, string tooltip)
    {
        return SeriesUi.Chip(rect, label, null, true, tooltip);
    }
}
