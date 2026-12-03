using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// The page chrome for every page of the new colony: the game's own title text is replaced by the
/// theme's title bar, the game's background is not drawn, and the margin shrinks so the theme's
/// window fills the page.
/// </summary>
[HarmonyPatch(typeof(Page), "DrawPageTitle")]
internal static class Patch_Page_DrawPageTitle
{
    private static bool Prefix(Page __instance)
    {
        return !NewColonyTab.IsThemed(__instance);
    }
}

[HarmonyPatch(typeof(Window), "Margin", MethodType.Getter)]
internal static class Patch_Window_Margin
{
    private static void Postfix(Window __instance, ref float __result)
    {
        if (NewColonyTab.IsThemed(__instance))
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
        if (__instance is Page && NewColonyTab.IsThemed(__instance))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
        }
    }
}

/// <summary>
/// The page's content sits 12 px inside the window, so nothing touches the frame.
/// </summary>
[HarmonyPatch(typeof(Page), "GetMainRect")]
internal static class Patch_Page_GetMainRect
{
    private static void Postfix(Page __instance, ref Rect __result)
    {
        if (NewColonyTab.IsThemed(__instance) && __result.width > 40f && __result.height > 40f)
        {
            // GetMainRect already reserves 45 px for the page's own title line, which is where the
            // theme's title bar sits; adding the bar's height again left a 45 px empty band.
            // A little more side room on the character page: its labels are drawn hard against the
            // page's edge and read as if they were squeezed into the frame.
            // The pawn list draws its rows from the page's own origin, not from this rect, so the
            // gutter is also what keeps its cards off the window's frame.
            float side = __instance is Page_ConfigureStartingPawns ? SeriesUi.Pad + 12f : SeriesUi.Pad;
            __result = GenUI.ContractedBy(__result, side);
        }
    }
}

/// <summary>
/// The game's own widgets, in the theme, while a new colony page draws: its buttons, its ticks and
/// the cards behind the scenario and storyteller pictures.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText),
    new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) })]
internal static class Patch_Widgets_ButtonText
{
    private static bool Prefix(Rect rect, string label, bool drawBackground, bool doMouseoverSound, bool active,
        TextAnchor? overrideTextAnchor, ref bool __result)
    {
        if ((!NewColonyScope.On && !DialogScope.On) || !drawBackground)
        {
            return true;
        }
        // The page paints a couple of its own bottom buttons (reset all / reset factions) from the
        // window's bottom edge, ten pixels below where the theme's foot centres a 38 px button. Any
        // button sitting on that edge is lifted into the same band, so the row reads as one row.
        __result = CoreWidgets.Button(FooterSlot(rect), label, null, Theme.HighlightGray, active);
        return false;
    }

    private static Rect FooterSlot(Rect rect)
    {
        Rect window = NewColonyTab.LastWindow;
        if (!NewColonyScope.On || window.height < 1f || rect.height < 20f)
        {
            return rect;
        }
        if (Mathf.Abs(rect.yMax - window.yMax) > 6f)
        {
            return rect;
        }
        // Every button on the foot line gets the theme's height and the same centre, so the page's
        // own 30 px buttons and the theme's 40 px ones sit in one row instead of two heights.
        const float height = 40f;
        return new Rect(rect.x, window.yMax - SeriesUi.FooterBarHeight + (SeriesUi.FooterBarHeight - height) / 2f,
            rect.width, height);
    }

}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.CheckboxLabeled))]
/// <summary>
/// The coloured overload: dialogs draw their own buttons with an explicit text colour, so the
/// plain overload alone leaves them looking like the game's tan plates.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText),
    new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(Color), typeof(bool), typeof(TextAnchor?) })]
internal static class Patch_Widgets_ButtonText_Colored
{
    private static bool Prefix(Rect rect, string label, bool drawBackground, bool doMouseoverSound, Color textColor,
        bool active, TextAnchor? overrideTextAnchor, ref bool __result)
    {
        if ((!NewColonyScope.On && !DialogScope.On) || !drawBackground)
        {
            return true;
        }
        __result = CoreWidgets.Button(rect, label, null, Theme.HighlightGray, active);
        return false;
    }
}

internal static class Patch_Widgets_CheckboxLabeled
{
    private static bool Prefix(Rect rect, string label, ref bool checkOn, bool disabled, Texture2D texChecked,
        Texture2D texUnchecked, bool placeCheckboxNearText, bool paintable)
    {
        if (!NewColonyScope.On && !DialogScope.On)
        {
            return true;
        }
        if (Mouse.IsOver(rect))
        {
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.045f));
        }
        Theme.LabelTruncated(new Rect(rect.x + 2f, rect.y, rect.width - 44f, rect.height), label, TextAnchor.MiddleLeft,
            disabled ? Theme.TextFaint : Theme.TextBright);
        Rect tick = new Rect(rect.xMax - 38f, Mathf.Round(rect.center.y - 11f), 22f, 22f);
        bool? set = CoreWidgets.Tick(tick, label, checkOn, Theme.HighlightGreen, !disabled, false, false, -1f, label, null);
        if (set.HasValue)
        {
            checkOn = set.Value;
        }
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawOptionBackground))]
internal static class Patch_Widgets_DrawOptionBackground
{
    private static bool Prefix(Rect rect, bool selected)
    {
        if (!NewColonyScope.On && !DialogScope.On)
        {
            return true;
        }
        CoreWidgets.Card(rect, selected, Theme.HighlightGreen);
        if (!selected)
        {
            Rounded.Border(rect, Faces.Fade(Theme.HighlightGray, 0.25f));
        }
        return false;
    }
}

/// <summary>
/// The strip of buttons at the foot of the starting site page (drawn by the page itself, over the
/// planet) gets the theme's window behind it instead of the game's.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), new[] { typeof(Rect) })]
internal static class Patch_Widgets_DrawWindowBackground
{
    private static bool Prefix(Rect rect)
    {
        if (!NewColonyScope.On && !DialogScope.On)
        {
            return true;
        }
        Rounded.WindowBackground(rect, Corners.All);
        return false;
    }
}

/// <summary>
/// Every new colony page draws its own foot at fixed rects; the theme keeps those rects and only
/// changes the widgets, so a button another mod adds to the same row stays where it belongs.
/// </summary>
[HarmonyPatch(typeof(Page), "DoBottomButtons")]
internal static class Patch_Page_DoBottomButtons
{
    [HarmonyPriority(800)]
    private static bool Prefix(Page __instance, Rect rect, string nextLabel, string midLabel, System.Action midAct,
        bool showNext, bool doNextOnKeypress)
    {
        if (!NewColonyTab.IsThemed(__instance))
        {
            return true;
        }
        try
        {
            string label = null;
            if (showNext)
            {
                label = nextLabel.NullOrEmpty() ? "Next".Translate().ToString() : nextLabel;
            }
            NewColonyTab.Footer(__instance, rect, label, midLabel, midAct);
        }
        catch (System.Exception ex)
        {
            Failsafe.Caught(ex);
            return true;
        }
        return false;
    }
}

/// <summary>
/// The game's own section box (the scenario description, the faction list) would be a grey plate
/// inside the theme's panel; the theme lets the content sit on its own surface instead.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawMenuSection))]
internal static class Patch_Widgets_DrawMenuSection
{
    private static bool Prefix(Rect rect)
    {
        if (!NewColonyScope.On && !DialogScope.On)
        {
            return true;
        }
        // The game asks for a section box in a lot of places (the character page's blocks, the lists).
        // Instead of hiding them - which left every page as loose rows on one surface - the box is
        // drawn in the theme's panel colour with its own edge, so the page keeps its structure.
        //
        // The character page is the exception: there the box is the body the cards and blocks float
        // on, so it takes the window's own black. A grey plate under grey cards left that page as one
        // flat slab, which is the "no depth" note the character card kept getting.
        if (Find.WindowStack?.currentlyDrawnWindow is Page_ConfigureStartingPawns)
        {
            Rounded.Fill(rect, Theme.BG);
            return false;
        }
        Rounded.Fill(rect, Theme.BGLight);
        Rounded.Border(rect, Theme.HighlightGray);
        return false;
    }
}

/// <summary>
/// The character page draws the two apparel switches at the window's own top right, which is the
/// theme's title bar; the theme draws them in the bar instead (NewColonyTab.DrawApparelToggles).
/// </summary>
[HarmonyPatch(typeof(Page_ConfigureStartingPawns), "DrawApparelOptions")]
internal static class Patch_ConfigureStartingPawns_DrawApparelOptions
{
    private static bool Prefix()
    {
        return !NewColonyScope.On;
    }
}

/// <summary>
/// The page draws its own xenotype button flush with the window's bottom edge, which leaves it 10 px
/// below the theme's foot row (and its rounded corner outside the frame). Shifting the vanilla
/// drawing inside a group lines it up without taking the button over.
/// </summary>
/// <summary>
/// The page draws its own xenotype button flush with the window's bottom edge, at its own height,
/// which next to the theme's foot read as a taller box than the chips beside it. The theme draws that
/// button in the foot instead (NewColonyTab.Footer), so the row is one row.
/// </summary>
[HarmonyPatch(typeof(Page_ConfigureStartingPawns), "DrawXenotypeEditorButton")]
internal static class Patch_ConfigureStartingPawns_DrawXenotypeEditorButton
{
    private static bool Prefix()
    {
        return !NewColonyScope.On;
    }
}

/// <summary>A second-level heading: icon, words and a hairline, on the panel colour.</summary>
internal static class Headings
{
    /// <summary>Set while our own heading text draws, so the label patch lets it through.</summary>
    internal static bool Drawing;

    public static void Secondary(Rect rect, string icon, string title)
    {
        // A band between the body and the panel colour: the pawn list sits on the window's black and
        // the character page's blocks on the panel grey, and one band has to read on both.
        Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.BGLight, 0.6f));
        Color old = GUI.color;
        GUI.color = Theme.TextDim;
        GUI.DrawTexture(new Rect(rect.x + 4f, rect.center.y - 8f, 16f, 16f), CoreWidgets.Icon(icon));
        GUI.color = old;
        bool wasDrawing = Drawing;
        Drawing = true;
        try
        {
            Theme.LabelTruncated(new Rect(rect.x + 26f, rect.y, rect.width - 30f, rect.height), title,
                TextAnchor.MiddleLeft, Theme.TextBright);
        }
        finally
        {
            Drawing = wasDrawing;
        }
        Rounded.Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Theme.HighlightGray);
    }
}

/// <summary>
/// Three jobs on the page's own labels, all in the theme: the "Health / Relations / Possessions"
/// lines become section headings, the pawn list's two captions become second-level headings, and the
/// loose "drag to reorder" line is dropped (the same hint already sits on the list items).
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(string) })]
internal static class Patch_Widgets_Label_String
{
    internal static bool Busy;

    private static bool Prefix(Rect rect, string label)
    {
        // Headings.Secondary draws through Theme.LabelTruncated -> Widgets.Label, so the heading's
        // own "Health" / "Relations" text must pass; only the page's separate vanilla label below it
        // is swallowed.
        if (Busy || Headings.Drawing || !NewColonyScope.On || label.NullOrEmpty())
        {
            return true;
        }
        string text = label.StripTags();
        if (text == "DragToReorder".Translate().ToString())
        {
            return false;
        }
        if (FootHints.IsHint(text))
        {
            Busy = true;
            try
            {
                FootHints.Draw(text);
            }
            finally
            {
                Busy = false;
            }
            return false;
        }
        if (text == "StartingPawnsSelected".Translate().ToString() ||
            text == "StartingPawnsLeftBehind".Translate().ToString())
        {
            Busy = true;
            try
            {
                Rect band = new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height);
                Headings.Secondary(band, text == "StartingPawnsSelected".Translate().ToString() ? "users" : "archive", text);
            }
            finally
            {
                Busy = false;
            }
            return false;
        }
        if (text != "Health".Translate().ToString() && text != "Relations".Translate().ToString() &&
            text != "Possessions".Translate().ToString())
        {
            return true;
        }
        // The right column's blocks draw the same second-level heading as the character card
        // (icon + left-aligned title + hairline, CharacterPage.RightColumn), so the game's own
        // centred "Health / Relations" line is dropped instead of restyled: keeping it painted a
        // second, centred title over the block's title strip (user's "改不掉的居中标题" note).
        return false;
    }
}

/// <summary>
/// The lines the pages pin to a corner of their own foot. They are translated strings drawn through
/// the TaggedString overload, which the string patch above never sees, so they get their own patch.
/// </summary>
internal static class FootHints
{
    private static string hint;

    private static string Hint => hint ?? (hint = "CanChangeStorytellerSettingsDuringPlay".Translate().ToString());

    public static bool IsHint(string text)
    {
        return text.Length > 8 && text == Hint;
    }

    /// <summary>Centred in the foot band, between the back chip and the one that moves on.</summary>
    public static void Draw(string text)
    {
        Rect window = NewColonyTab.LastWindow;
        if (window.height < 1f)
        {
            return;
        }
        Rect band = new Rect(window.x + 180f, window.yMax - SeriesUi.FooterBarHeight,
            window.width - 360f, SeriesUi.FooterBarHeight);
        Theme.LabelTruncated(band, text, TextAnchor.MiddleCenter, Theme.TextDim, GameFont.Tiny);
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(TaggedString) })]
internal static class Patch_Widgets_Label_Tagged
{
    private static bool Prefix(Rect rect, TaggedString label)
    {
        // A dialog that the theme gives a title bar to draws its own title right under it; that one
        // call is the only label swallowed.
        if (DialogFrame.SwallowLabel)
        {
            DialogFrame.SwallowLabel = false;
            return false;
        }
        if (Patch_Widgets_Label_String.Busy || !NewColonyScope.On)
        {
            return true;
        }
        string text = label.RawText;
        if (text == null || !FootHints.IsHint(text))
        {
            return true;
        }
        Patch_Widgets_Label_String.Busy = true;
        try
        {
            FootHints.Draw(text);
        }
        finally
        {
            Patch_Widgets_Label_String.Busy = false;
        }
        return false;
    }
}

/// <summary>
/// The page's right pane - the card and the three columns beside it - drawn by the theme, so the
/// blocks start at the card's top instead of 100 px below it.
/// </summary>
[HarmonyPatch(typeof(StartingPawnUtility), nameof(StartingPawnUtility.DrawPortraitArea))]
internal static class Patch_StartingPawnUtility_DrawPortraitArea
{
    private static bool Prefix(Rect rect, int pawnIndex, bool renderClothes, bool renderHeadgear)
    {
        if (!NewColonyScope.On)
        {
            return true;
        }
        try
        {
            // The page ends the card's rect where its own summary strip starts, which is far above
            // the foot; the theme's summary panel is pinned to the foot instead, so the card is
            // stretched down to it and the band of empty window between the two is gone.
            Rect window = NewColonyTab.LastWindow;
            if (window.height > 1f && TeamSkillPanel.LastHeight > 1f)
            {
                float panelTop = window.yMax - SeriesUi.FooterBarHeight - 10f - TeamSkillPanel.LastHeight;
                if (panelTop - 12f > rect.yMax)
                {
                    rect.yMax = panelTop - 12f;
                }
            }
        }
        catch (System.Exception ex)
        {
            Failsafe.Caught(ex);
        }
        return !CharacterPage.Draw(rect, pawnIndex, renderClothes, renderHeadgear);
    }
}

/// <summary>The team skill summary, drawn by the theme.</summary>
[HarmonyPatch(typeof(StartingPawnUtility), nameof(StartingPawnUtility.DrawSkillSummaries))]
internal static class Patch_StartingPawnUtility_DrawSkillSummaries
{
    private static bool Prefix(ref Rect rect)
    {
        if (!NewColonyScope.On)
        {
            return true;
        }
        // The page leaves a gap between the card and the summary; the panel is lifted into it so
        // the two blocks read as one column instead of the summary floating below the card.
        // Up into the gap above it, and its bottom up as well: the page hands the panel a rect that
        // runs into the foot, and the summary panel was covering the top of the button row.
        rect = new Rect(rect.x, rect.y - 16f, rect.width, rect.height - 26f);
        return !TeamSkillPanel.Draw(rect);
    }
}

/// <summary>The character page's card, drawn by the theme when the page is themed.</summary>
[HarmonyPatch(typeof(CharacterCardUtility), nameof(CharacterCardUtility.DrawCharacterCard))]
internal static class Patch_CharacterCardUtility_DrawCharacterCard_Themed
{
    private static bool Prefix(Rect rect, Pawn pawn)
    {
        if (!NewColonyScope.On)
        {
            return true;
        }
        return !CharacterPanel.Draw(rect, pawn);
    }
}

/// <summary>
/// The pawn list draws its rows from the page's own origin and clips them to the rect it is given,
/// which is the panel's own rect: the cards and the "selected" heading sat on the panel's border.
/// Insetting the rect gives the list a margin on every side, the same amount, and leaves the
/// heading clear of the border - a matrix shift moved the content but not the panel, so the margins
/// came out uneven.
/// </summary>
[HarmonyPatch(typeof(Page_ConfigureStartingPawns), "DrawPawnList")]
internal static class Patch_ConfigureStartingPawns_DrawPawnList
{
    private static void Prefix(ref Rect rect)
    {
        if (!NewColonyScope.On)
        {
            return;
        }
        try
        {
            // The column is a panel of its own, like the cards and blocks beside it: the layout puts
            // it at (16, 52, 134) inside the window and it ends on the same line as the team skill
            // panel (14 px of black above the foot band), so the two bottom edges read as one row.
            Rect window = NewColonyTab.LastWindow;
            float height = window.height > 200f ? window.height : rect.height + 40f;
            Rect panel = new Rect(16f, 52f, 134f, height - 52f - SeriesUi.FooterBarHeight - 14f);
            SeriesUi.Panel(panel, 6f);
            rect = panel;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>
/// The game's radio ring, in the theme's shapes. Both the labelled helper and Listing_Standard's
/// own radio end up in this one draw call, so the storyteller page and the anomaly settings dialog
/// get the same button without either of them being touched.
/// </summary>
[HarmonyPatch(typeof(Widgets), "RadioButtonDraw")]
internal static class Patch_Widgets_RadioButtonDraw
{
    private static bool Prefix(float x, float y, bool chosen, bool disabled)
    {
        if (!NewColonyScope.On && !DialogScope.On)
        {
            return true;
        }
        SeriesUi.Radio(new Rect(x, y, 24f, 24f), chosen, disabled);
        return false;
    }
}

/// <summary>
/// The slider, in the theme's shapes. The game's own drawing stays in charge of the drag - this only
/// repaints over the track it left behind, so grabbing and dragging behave exactly as before.
/// The overload has to be named by its full parameter list: Widgets has two HorizontalSlider methods,
/// and a bare name throws an ambiguous match that used to abort every patch class after this one.
/// </summary>
[HarmonyPatch(typeof(Widgets), "HorizontalSlider", new[]
{
    typeof(Rect), typeof(float), typeof(float), typeof(float), typeof(bool),
    typeof(string), typeof(string), typeof(string), typeof(float)
})]
internal static class Patch_Widgets_HorizontalSlider
{
    private static void Postfix(Rect rect, float value, float min, float max, ref float __result)
    {
        if (!DialogScope.On || max <= min)
        {
            return;
        }
        try
        {
            float fraction = Mathf.Clamp01((__result - min) / (max - min));
            Rect track = new Rect(rect.x, Mathf.Round(rect.center.y - 4f), rect.width, 8f);
            // The game's track has its own shape and ticks; the surface behind it is flat, so the
            // strip is repainted before the theme's track goes down.
            Rounded.Fill(new Rect(track.x, track.y - 6f, track.width, track.height + 12f), Theme.BG);
            Rounded.Fill(track, Color.Lerp(Theme.BG, Theme.HighlightGray, 0.3f));
            if (fraction > 0f)
            {
                Rounded.Fill(new Rect(track.x, track.y, track.width * fraction, track.height),
                    Theme.HighlightGreen);
            }
            Rect handle = new Rect(track.x + track.width * fraction - 5f, track.y - 5f, 10f, track.height + 10f);
            Rounded.Fill(handle, Theme.TextBright);
            Rounded.Border(handle, Theme.HighlightGray);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}
