using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedMainMenu;

/// <summary>
/// The entry screen's menu: a panel behind each of its two columns, and the game's own rows drawn as
/// the theme's chips. The game still builds the list and runs it, so anything another mod swaps in
/// there (the scenario editor's fork replaces 查看剧本's action, for one) keeps working.
/// </summary>
[HarmonyPatch(typeof(MainMenuDrawer), "MainMenuOnGUI")]
internal static class Patch_MainMenuDrawer_MainMenuOnGUI
{
    [HarmonyPriority(800)]
    private static void Prefix()
    {
        if (MainMenuTab.On)
        {
            MainMenuTab.Enter();
        }
    }

    private static Exception Finalizer(Exception __exception)
    {
        MainMenuTab.Leave();
        return __exception;
    }
}

/// <summary>
/// A panel behind each column, sized to the list the game is about to draw. Runs before the game's
/// own drawing, and lets it run: only the look changes, never the list.
/// </summary>
[HarmonyPatch(typeof(OptionListingUtility), "DrawOptionListing")]
internal static class Patch_OptionListingUtility_DrawOptionListing
{
    private static void Prefix(Rect rect, List<ListableOption> optList)
    {
        if (!MainMenuScope.On || optList == null || optList.Count == 0)
        {
            return;
        }
        try
        {
            MainMenuTab.DrawPanel(rect, optList);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>
/// The entry screen's own boxes — the translation notice at the top left and the expansion icon
/// strip — in the theme's surface, so the chips inside them have something to stand out against.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), new[] { typeof(Rect) })]
internal static class Patch_Widgets_DrawWindowBackground
{
    private static bool Prefix(Rect rect)
    {
        if (!MainMenuScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, Theme.BGLight);
        Rounded.Border(rect, Theme.BGDark);
        return false;
    }
}

/// <summary>The game's own menu buttons, as the theme's chips.</summary>
[HarmonyPatch(typeof(ListableOption), "DrawOption", new[] { typeof(Vector2), typeof(float) })]
internal static class Patch_ListableOption_DrawOption
{
    private static bool Prefix(ListableOption __instance, Vector2 pos, float width, ref float __result)
    {
        if (!MainMenuScope.On)
        {
            return true;
        }
        Rect rect;
        __result = MainMenuTab.DrawRow(pos, width, __instance.label, null, false, out rect);
        if (Widgets.ButtonInvisible(rect))
        {
            __instance.action?.Invoke();
        }
        return false;
    }
}

/// <summary>The links column: its pictures, its words, and the link that opens.</summary>
[HarmonyPatch(typeof(ListableOption_WebLink), "DrawOption", new[] { typeof(Vector2), typeof(float) })]
internal static class Patch_ListableOption_WebLink_DrawOption
{
    private static bool Prefix(ListableOption_WebLink __instance, Vector2 pos, float width, ref float __result)
    {
        if (!MainMenuScope.On)
        {
            return true;
        }
        Rect rect;
        __result = MainMenuTab.DrawRow(pos, width, __instance.label, __instance.image, true, out rect);
        if (Widgets.ButtonInvisible(rect))
        {
            if (__instance.action != null)
            {
                __instance.action();
            }
            else if (!__instance.url.NullOrEmpty())
            {
                Application.OpenURL(__instance.url);
            }
        }
        return false;
    }
}

/// <summary>
/// The language picker under the links is the game's own button; in the scope it comes out as one
/// more chip of the menu.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText),
    new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) })]
internal static class Patch_Widgets_ButtonText
{
    private static bool Prefix(Rect rect, string label, bool drawBackground, bool doMouseoverSound, bool active,
        TextAnchor? overrideTextAnchor, ref bool __result)
    {
        if (!MainMenuScope.On || !drawBackground)
        {
            return true;
        }
        if (label == LanguageDatabase.activeLanguage.FriendlyNameNative)
        {
            // The language picker is the one button in the menu that the game draws at the column's
            // full width and height; inset it so it sits in the panel like the rows above it.
            label = MainMenuTab.NativeShortName(label);
            rect = new Rect(rect.x + 8f, Mathf.Round(rect.center.y - 20f), rect.width - 16f, 40f);
        }
        __result = SeriesUi.Chip(rect, label, null, active);
        return false;
    }
}
