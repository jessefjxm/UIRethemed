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
            // The band is a fill, so it paints over the window's own outline; without this the page
            // ends in a flat strip with no frame under the bottom row of buttons.
            Rounded.WindowBorder(rect, Corners.All);
            // The page lays its columns out from (0,0); the theme moves that origin in so the lists,
            // the details and the button row keep a margin from the window's frame.
            // Leave the foot band empty: the page lays its own button row out from the bottom edge of
            // this rect, so a shorter rect is what puts that row inside the band.
            // The page lays its own bottom row out from this rect's bottom edge; the band needs 44
            // of it (30 px row + 14 above and below), which is what puts the row level in the band.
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

    private static void Prefix(ref Rect modListArea)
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
            // The list also loses twelve pixels at the bottom: the rows used to run four pixels into
            // the foot band, so the panel under them reached past the band's top edge.
            // Eight pixels off the right as well: the scroll bar is drawn inside the list's right
            // edge, and with the full width it sat on the panel's border.
            Rect area = new Rect(modListArea.x, modListArea.y, Mathf.Max(60f, modListArea.width - 8f),
                Mathf.Max(60f, modListArea.height - 12f));
            // The panel starts at the header strip instead of five pixels above it: at y-5-Head its
            // top edge sat three pixels inside the search box above.
            Rect panel = new Rect(modListArea.x + 2f, area.y - Head, modListArea.width - 4f,
                area.height + Head + 4f);
            SeriesUi.Panel(panel, 5f);
            Rect head = new Rect(panel.x + 5f, panel.y + 5f, panel.width - 10f, Head - 6f);
            Rounded.Fill(head, Theme.BGDark);
            string caption = column == 0 ? "Disabled".Translate().ToString() : "Enabled".Translate().ToString();
            Theme.LabelTruncated(new Rect(head.x + 8f, head.y, head.width - 16f, head.height), caption,
                TextAnchor.MiddleLeft, Theme.TextBright);
            column++;
            modListArea = area;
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
    private static void Prefix(ref Rect r)
    {
        if (!ModsConfigScope.On)
        {
            return;
        }
        try
        {
            // The page starts the details at the group's own top; a panel drawn five pixels above it
            // was clipped, which is why the card had no top corners. The group also moves down six
            // pixels: the preview is drawn at the group's own y, so it used to cover the card's top
            // edge and its corners. Shrinking the group puts the card's bottom clear of the foot
            // band as well - the card used to run four pixels into it.
            r.y += 6f;
            r.height -= 22f;
            // The page's group clips at the content edge, and the panel used to reach five pixels past
            // it: the fill was cut there and its right border disappeared. Six pixels less on the
            // right puts the whole card, border included, inside the clip.
            r.width -= 6f;
            SeriesUi.Panel(new Rect(r.x - 5f, r.y - 6f, r.width + 10f, r.height + 6f - 40f), 8f);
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
        // The details' two actions are laid out by the page's own WidgetRow, which stops flush with
        // the card's right edge. The theme gives them its own chips, one step in from the edge and a
        // little shorter, so they sit inside the card instead of on its border. No icon: WidgetRow
        // works out the widths from the words alone, and the icon would take the room the words need
        // (the first attempt printed "…" and "高…").
        string disable = "Disable".Translate().ToString();
        string enable = "Enable".Translate().ToString();
        string more = "MoreActions".Translate().ToString();
        if (label == disable || label == enable || label == more)
        {
            Rect chip = new Rect(rect.x - 8f, rect.y + 3f, rect.width, rect.height - 8f);
            __result = SeriesUi.Chip(chip, label);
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

/// <summary>
/// The selected mod's name. The page draws it with the string overload of Widgets.Label (ModMetaData
/// .Name is a string), so the heading is drawn here rather than in the TaggedString patch.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(string) })]
internal static class Patch_Widgets_Label_String
{
    private static bool Prefix(Rect rect, string label)
    {
        if (!ModsConfigScope.On || label.NullOrEmpty())
        {
            return true;
        }
        if (Text.Font == GameFont.Medium && Mathf.Approximately(rect.height, 40f) && rect.width > 200f &&
            !label.Contains("\n"))
        {
            SeriesUi.Heading(new Rect(rect.x, rect.y, rect.width, 34f), "package", label.StripTags());
            return false;
        }
        return true;
    }
}

/// <summary>The page's own "Disabled / Enabled" labels are replaced by the panel heading strips.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(TaggedString) })]
internal static class Patch_Widgets_Label_Tagged
{
    // The patched method takes a TaggedString; the prefix must take the same type or Harmony
    // refuses to bind the argument (and then the whole PatchAll is lost).
    private static bool Prefix(Rect rect, TaggedString label)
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
        if (text == "Disabled".Translate().ToString() || text == "Enabled".Translate().ToString())
        {
            return false;
        }
        // The selected mod's name is the page's only Medium-font label in a 40 px line. The theme
        // draws that line as a second-level heading instead of the game's plain title.
        if (Text.Font == GameFont.Medium && Mathf.Approximately(rect.height, 40f) && rect.width > 200f &&
            !text.Contains("\n"))
        {
            SeriesUi.Heading(new Rect(rect.x, rect.y, rect.width, 34f), "package", text);
            return false;
        }
        return true;
    }
}


/// <summary>
/// The source icon on every row (Steam workshop / mods folder) is drawn at 24 px, which is the whole
/// 26 px row and starts on the list panel's border. The theme draws it at 16 px, six pixels in, and
/// keeps the tooltip and the click the icon always had.
/// </summary>
[HarmonyPatch(typeof(ContentSourceUtility), nameof(ContentSourceUtility.DrawContentSource))]
internal static class Patch_ContentSource_DrawContentSource
{
    private static bool Prefix(Rect r, ContentSource source, Action clickAction)
    {
        if (!ModsConfigScope.On)
        {
            return true;
        }
        Rect icon = new Rect(r.x + 6f, r.y + r.height / 2f - 8f, 16f, 16f);
        GUI.DrawTexture(icon, source.GetIcon());
        if (Mouse.IsOver(icon))
        {
            TooltipHandler.TipRegion(icon,
                () => "Source".Translate() + ": " + source.HumanLabel(), (int)(r.x + r.y * 56161f));
            Widgets.DrawHighlight(icon);
        }
        if (clickAction != null && Widgets.ButtonInvisible(icon))
        {
            clickAction();
        }
        return false;
    }
}
