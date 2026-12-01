using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedModsConfig;

/// <summary>
/// The page's own window: no game background, no game margin, a title bar of the theme's, and the
/// page's layout moved down below it.
/// </summary>
[HarmonyPatch(typeof(Page_ModsConfig), "DoWindowContents")]
internal static class Patch_PageModsConfig_DoWindowContents
{
    [HarmonyPriority(800)]
    private static bool Prefix(Page_ModsConfig __instance, ref Rect rect)
    {
        if (!ModsConfigTab.Themed(__instance))
        {
            return true;
        }
        __instance.doWindowBackground = false;
        __instance.doCloseX = false;
        try
        {
            ModsConfigTab.Shell(rect, () => __instance.Close());
            SeriesUi.FooterBar(rect, SeriesUi.FooterBand);
            // The page lays its columns out from (0,0); the theme moves that origin in so the lists,
            // the details and the button row keep a margin from the window's frame.
            // Leave the foot band empty: the page lays its own button row out from the bottom edge of
            // this rect, so a shorter rect is what puts that row inside the band.
            rect = new Rect(rect.x + 16f, rect.y + 40f + 10f, rect.width - 32f,
                rect.height - 40f - 10f - (SeriesUi.FooterBand - 44f));
            Patch_PageModsConfig_DoModList.ResetFrame();
            ModsConfigScope.On = true;
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            ModsConfigScope.On = false;
            __instance.doWindowBackground = true;
            return true;
        }
    }

    private static Exception Finalizer(Exception __exception)
    {
        ModsConfigTab.Done();
        return __exception;
    }
}

/// <summary>One panel behind each of the page's two mod lists.</summary>
[HarmonyPatch(typeof(Page_ModsConfig), "DoModList")]
internal static class Patch_PageModsConfig_DoModList
{
    private const float Head = 38f;
    private static int column;

    public static void ResetFrame()
    {
        column = 0;
    }

    private static void Prefix(Rect modListArea)
    {
        if (!ModsConfigScope.On)
        {
            return;
        }
        try
        {
            // The page puts its two columns four pixels apart, and a panel reaching five pixels out of
            // each column then overlaps its neighbour by six: the pair read as one slab with a seam.
            // The panels stop two pixels inside their columns instead, so the two cards have a gutter.
            Rect panel = new Rect(modListArea.x + 2f, modListArea.y - 5f - Head, modListArea.width - 4f,
                modListArea.height + 10f + Head);
            SeriesUi.Panel(panel, 5f);
            Rect head = new Rect(panel.x + 5f, panel.y + 5f, panel.width - 10f, Head - 6f);
            Rounded.Fill(head, Theme.BGDark);
            string caption = column == 0 ? "Disabled".Translate().ToString() : "Enabled".Translate().ToString();
            Theme.LabelTruncated(new Rect(head.x + 8f, head.y, head.width - 16f, head.height), caption,
                TextAnchor.MiddleLeft, Theme.TextBright);
            column++;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>
/// The page only tints rows that are in its multi-selection set, so the row the details belong to
/// looked exactly like the others. The theme paints that one row green.
/// </summary>
[HarmonyPatch(typeof(Page_ModsConfig), "DoModRow")]
internal static class Patch_PageModsConfig_DoModRow
{
    private static readonly System.Reflection.FieldInfo Primary =
        AccessTools.Field(typeof(Page_ModsConfig), "primarySelectedMod");

    private static void Prefix(Page_ModsConfig __instance, Rect r, ModMetaData mod)
    {
        if (!ModsConfigScope.On || Primary == null)
        {
            return;
        }
        try
        {
            if (!ReferenceEquals(Primary.GetValue(__instance), mod))
            {
                return;
            }
            Rounded.Fill(r, Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.30f));
            Rounded.Border(r, Theme.HighlightGreen);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>A panel behind the selected mod's details.</summary>
[HarmonyPatch(typeof(Page_ModsConfig), "DoModInfo")]
internal static class Patch_PageModsConfig_DoModInfo
{
    private static void Prefix(Rect r)
    {
        if (!ModsConfigScope.On)
        {
            return;
        }
        try
        {
            // The details stop above the foot row, or the panel runs under the buttons.
            SeriesUi.Panel(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f - 46f), 8f);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>The game's title line is replaced by the theme's title bar.</summary>
[HarmonyPatch(typeof(Page), "DrawPageTitle")]
internal static class Patch_Page_DrawPageTitle
{
    private static bool Prefix(Page __instance)
    {
        return !ModsConfigTab.Themed(__instance);
    }
}

/// <summary>
/// This page overrides the window's margin (25), so the theme's window has to zero that override
/// as well as the base one, or the theme is drawn inside a 25 px frame and the game's close button
/// lands outside it.
/// </summary>
[HarmonyPatch(typeof(Page_ModsConfig), "Margin", MethodType.Getter)]
internal static class Patch_PageModsConfig_Margin
{
    private static void Postfix(ref float __result)
    {
        if (ModsConfigTab.On)
        {
            __result = 0f;
        }
    }
}

[HarmonyPatch(typeof(Window), "Margin", MethodType.Getter)]
internal static class Patch_Window_Margin
{
    private static void Postfix(Window __instance, ref float __result)
    {
        if (ModsConfigTab.Themed(__instance))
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
        if (__instance is Page_ModsConfig page && ModsConfigTab.Themed(page))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
            ModsConfigTab.Opened();
        }
    }
}

/// <summary>The page's rows: a quiet tint for the odd rows, the theme's green for the selected one.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawLightHighlight))]
internal static class Patch_Widgets_DrawLightHighlight
{
    private static bool Prefix(Rect rect)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.035f));
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawHighlightSelected))]
internal static class Patch_Widgets_DrawHighlightSelected
{
    private static bool Prefix(Rect rect)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.30f));
        return false;
    }
}

/// <summary>The page's panels (the drag preview and its own sections) in the theme's surface.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), new[] { typeof(Rect) })]
internal static class Patch_Widgets_DrawWindowBackground
{
    private static bool Prefix(Rect rect)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, Theme.BGLight);
        Rounded.Border(rect, Theme.BGDark);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawMenuSection))]
internal static class Patch_Widgets_DrawMenuSection
{
    private static bool Prefix(Rect rect)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        SeriesUi.Panel(rect, 5f);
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
        if (!ModsConfigScope.On || !drawBackground)
        {
            return true;
        }
        if (label == "SaveModChanges".Translate().ToString())
        {
            __result = SeriesUi.Primary(rect, label);
            return false;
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
        if (!ModsConfigScope.On)
        {
            return true;
        }
        SeriesUi.TickRow(rect, label, ref checkOn);
        return false;
    }
}

/// <summary>
/// The page's search box is the game's own field; in the scope it is drawn as the series' search
/// (magnifier inside the well, hint, clear button) while the page keeps its filter object.
/// </summary>
[HarmonyPatch(typeof(QuickSearchWidget), "OnGUI")]
internal static class Patch_QuickSearchWidget_OnGUI
{
    private static bool Prefix(QuickSearchWidget __instance, Rect rect, Action onFilterChange, Action onClear)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        try
        {
            string text = __instance.filter.Text ?? string.Empty;
            bool changed = SearchField.Draw(rect, ref text, "UIRethemedModsConfigSearch",
                "UIRethemedModsConfig_SearchHint".Translate().ToString());
            if (changed)
            {
                __instance.filter.Text = text;
                onFilterChange?.Invoke();
            }
            return false;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return true;
        }
    }
}

/// <summary>The page's own "Disabled / Enabled" labels are replaced by the panel heading strips.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(TaggedString) })]
internal static class Patch_Widgets_Label_Tagged
{
    // The patched method takes a TaggedString; the prefix must take the same type or Harmony
    // refuses to bind the argument (and then the whole PatchAll is lost).
    private static bool Prefix(TaggedString label)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        string text = label.RawText;
        if (text.NullOrEmpty())
        {
            return true;
        }
        return !(text == "Disabled".Translate().ToString() || text == "Enabled".Translate().ToString());
    }
}
