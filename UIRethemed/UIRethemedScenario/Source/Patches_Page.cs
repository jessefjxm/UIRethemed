using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedScenario;

/// <summary>
/// The page's window: no game background, no square shadow, no game margin, and the page's own
/// content replaced by this mod's layout (the page keeps its scenario and its dialogs).
/// </summary>
[HarmonyPatch(typeof(Page_ScenarioEditor), "DoWindowContents")]
internal static class Patch_Page_ScenarioEditor_DoWindowContents
{
    [HarmonyPriority(800)]
    private static bool Prefix(Page_ScenarioEditor __instance, Rect rect)
    {
        if (!ScenarioTab.Themed(__instance))
        {
            return true;
        }
        __instance.doWindowBackground = false;
        __instance.drawShadow = false;
        try
        {
            ScenarioTab.Draw(__instance, rect);
            ScenarioScope.On = true;
            return false;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            ScenarioScope.On = false;
            __instance.doWindowBackground = true;
            __instance.drawShadow = true;
            return true;
        }
    }

    private static Exception Finalizer(Exception __exception)
    {
        ScenarioTab.Done();
        return __exception;
    }
}

/// <summary>
/// The page's foot is drawn by the page itself (and by ScenarioAmender's page after it), so the
/// theme takes that one call over and puts its own buttons there, with the same labels.
/// </summary>
[HarmonyPatch(typeof(Page), "DoBottomButtons")]
internal static class Patch_Page_DoBottomButtons
{
    [HarmonyPriority(800)]
    private static bool Prefix(Page __instance, Rect rect, string nextLabel, string midLabel, Action midAct,
        bool showNext, bool doNextOnKeypress)
    {
        if (!(__instance is Page_ScenarioEditor page) || !ScenarioTab.Themed(page))
        {
            return true;
        }
        try
        {
            ScenarioTab.Footer(page, rect, showNext ? nextLabel : null, midLabel, midAct);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return true;
        }
        return false;
    }
}

/// <summary>
/// The game's title line is replaced by the theme's title bar.
/// </summary>
[HarmonyPatch(typeof(Page), "DrawPageTitle")]
internal static class Patch_Page_DrawPageTitle
{
    private static bool Prefix(Page __instance)
    {
        return !ScenarioTab.Themed(__instance);
    }
}

/// <summary>
/// The page's margin and background: the theme's window is drawn at the whole window rect, so the
/// game's own 18 px margin and its background are both off while the page is themed.
/// </summary>
[HarmonyPatch(typeof(Window), "Margin", MethodType.Getter)]
internal static class Patch_Window_Margin
{
    private static void Postfix(Window __instance, ref float __result)
    {
        if (ScenarioTab.Themed(__instance))
        {
            __result = 0f;
        }
    }
}

[HarmonyPatch(typeof(Window), "PostOpen")]
internal static class Patch_Window_PostOpen
{
    private static void Postfix(Window __instance)
    {
        if (__instance is Page_ScenarioEditor page && ScenarioTab.Themed(page))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
        }
    }
}

/// <summary>
/// The description's own menu section becomes the theme's panel, and the few game widgets the page's
/// edit interface still draws come out in the theme while it draws.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawMenuSection))]
internal static class Patch_Widgets_DrawMenuSection
{
    private static bool Prefix(Rect rect)
    {
        if (!ScenarioScope.On)
        {
            return true;
        }
        // The info panel is drawn by the theme with its own title strip; the game's own section
        // would be a second panel inside it.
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
        if (!ScenarioScope.On || !drawBackground)
        {
            return true;
        }
        __result = SeriesUi.Chip(rect, label, null, active);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.CheckboxLabeled))]
internal static class Patch_Widgets_CheckboxLabeled
{
    private static bool Prefix(Rect rect, string label, ref bool checkOn, bool disabled, Texture2D texChecked,
        Texture2D texUnchecked, bool placeCheckboxNearText, bool paintable)
    {
        if (!ScenarioScope.On)
        {
            return true;
        }
        SeriesUi.TickRow(rect, label, ref checkOn);
        return false;
    }
}
