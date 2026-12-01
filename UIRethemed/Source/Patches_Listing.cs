using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The three rows the game's options are made of, re-themed only while the options window draws.
/// Everything else in the game keeps the game's own rows: <see cref="OptionsScope"/> is on for the
/// length of this mod's own draw and off the rest of the time.
/// </summary>
[HarmonyPatch(typeof(Listing_Standard), "CheckboxLabeled",
    new[] { typeof(string), typeof(bool), typeof(string), typeof(float), typeof(float) },
    new[] { ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal })]
internal static class Patch_Listing_CheckboxLabeled
{
    private static bool Prefix(Listing_Standard __instance, string label, ref bool checkOn, string tooltip, float height, float labelPct)
    {
        if (!OptionsScope.On)
        {
            return true;
        }
        float rowHeight = height != 0f ? height : Text.CalcHeight(label, __instance.ColumnWidth * labelPct);
        rowHeight = Mathf.Max(rowHeight, 30f);
        // Full column width: the tick then lands on the same right edge as every other control.
        Rect rect = __instance.GetRect(rowHeight);
        if (OptionsRows.Visible(__instance, rect))
        {
            OptionsRows.Hover(rect);
            OptionsRows.Tip(rect, label, tooltip);
            OptionsRows.Label(rect, label, Theme.TextBright);
            checkOn = OptionsRows.Tick(rect, label, checkOn, true, tooltip);
        }
        __instance.Gap(__instance.verticalSpacing);
        return false;
    }
}

[HarmonyPatch(typeof(Listing_Standard), "ButtonTextLabeledPct",
    new[] { typeof(string), typeof(string), typeof(float), typeof(TextAnchor), typeof(string), typeof(string), typeof(Texture2D) })]
internal static class Patch_Listing_ButtonTextLabeledPct
{
    private static bool Prefix(Listing_Standard __instance, string label, string buttonLabel, float labelPct, TextAnchor anchor,
        string highlightTag, string tooltip, Texture2D labelIcon, ref bool __result)
    {
        if (!OptionsScope.On)
        {
            return true;
        }
        float rowHeight = Mathf.Max(Text.CalcHeight(label, __instance.ColumnWidth * labelPct), OptionsRows.Height);
        Rect rect = __instance.GetRect(rowHeight);
        __result = false;
        Rect left = rect.LeftPart(labelPct);
        Rect right = rect.RightPart(1f - labelPct);
        right.y = Mathf.Round(rect.y + (rect.height - OptionsRows.Height) / 2f);
        right.height = OptionsRows.Height;
        if (highlightTag != null)
        {
            UIHighlighter.HighlightOpportunity(rect, highlightTag);
        }
        if (!OptionsRows.Visible(__instance, rect))
        {
            __instance.Gap(__instance.verticalSpacing);
            return false;
        }
        OptionsRows.Hover(rect);
        OptionsRows.Label(left, label, Theme.TextBright);
        if (labelIcon != null)
        {
            float textWidth = Mathf.Min(Text.CalcSize(label).x + 10f, left.width - 30f);
            GUI.DrawTexture(new Rect(left.x + 8f + textWidth, Mathf.Round(left.center.y - 10f), 20f, 20f), labelIcon);
        }
        OptionsRows.Tip(left, label, tooltip);
        __result = OptionsRows.Button(new Rect(right.x + 2f, right.y, right.width - 4f, right.height),
            buttonLabel.Truncate(right.width - 24f), tooltip);
        __instance.Gap(__instance.verticalSpacing);
        return false;
    }
}

[HarmonyPatch(typeof(Listing_Standard), "SliderLabeled",
    new[] { typeof(string), typeof(float), typeof(float), typeof(float), typeof(float), typeof(string) })]
internal static class Patch_Listing_SliderLabeled
{
    private static bool Prefix(Listing_Standard __instance, string label, float val, float min, float max, float labelPct,
        string tooltip, ref float __result)
    {
        if (!OptionsScope.On)
        {
            return true;
        }
        Rect rect = __instance.GetRect(OptionsRows.Height);
        __result = val;
        if (!OptionsRows.Visible(__instance, rect))
        {
            __instance.Gap(__instance.verticalSpacing);
            return false;
        }
        Rect left = rect.LeftPart(labelPct);
        Rect right = rect.RightPart(1f - labelPct);
        OptionsRows.Hover(rect);
        OptionsRows.Label(left, label, Theme.TextBright);
        OptionsRows.Tip(left, label, tooltip);
        float step = Mathf.Max((max - min) / 100f, 0.001f);
        Rect bar = new Rect(right.x + 8f, Mathf.Round(right.center.y - 13f), Mathf.Max(60f, right.width - 16f), 26f);
        int id = (label.GetHashCode() ^ Mathf.RoundToInt(rect.y) ^ 0x4F9A11) & 0x7FFFFFFF;
        __result = CoreWidgets.Slider(bar, id, val, min, max, step, Theme.HighlightBlue);
        __instance.Gap(__instance.verticalSpacing);
        return false;
    }
}
