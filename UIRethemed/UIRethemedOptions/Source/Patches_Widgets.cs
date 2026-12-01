using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The few places the game's options draw a widget of their own rather than a list row: a tick, a
/// card behind a mod's name, and a plain button. Themed only inside the options window.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.CheckboxLabeled))]
internal static class Patch_Widgets_CheckboxLabeled
{
    private static bool Prefix(Rect rect, string label, ref bool checkOn, bool disabled, Texture2D texChecked,
        Texture2D texUnchecked, bool placeCheckboxNearText, bool paintable)
    {
        if (!OptionsScope.On)
        {
            return true;
        }
        OptionsRows.Hover(rect);
        OptionsRows.Label(rect, label, disabled ? Theme.TextFaint : Theme.TextBright);
        checkOn = OptionsRows.Tick(rect, label, checkOn, !disabled, null);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawOptionBackground))]
internal static class Patch_Widgets_DrawOptionBackground
{
    private static bool Prefix(Rect rect, bool selected)
    {
        if (!OptionsScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, selected ? Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.30f) : Theme.BG);
        Rounded.Border(rect, selected ? Theme.HighlightGreen : Theme.BGDark);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText),
    new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) })]
internal static class Patch_Widgets_ButtonText
{
    private static bool Prefix(Rect rect, string label, bool drawBackground, bool doMouseoverSound, bool active,
        TextAnchor? overrideTextAnchor, ref bool __result)
    {
        if (!OptionsScope.On || !drawBackground)
        {
            return true;
        }
        __result = SeriesUi.Chip(rect, label, null, active);
        return false;
    }
}
