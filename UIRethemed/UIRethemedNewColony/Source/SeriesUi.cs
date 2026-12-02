using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// The series' own furniture, drawn the way the author's menu window draws it: a lighter panel,
/// near-black chips on it with a dark outline that lifts on hover, and a green raised button for the
/// one action that moves on. Kept in this mod so it doesn't depend on anything but Core.
/// </summary>
internal static class SeriesUi
{
    public const float Pad = 12f;
    public const float ChipHeight = 38f;
    public const float ChipGap = 8f;
    public const float FooterHeight = 38f;

    /// <summary>The foot every themed page shares: a 58 px band with 38 px buttons level in it.</summary>
    public const float FooterBarHeight = 58f;

    public const float FooterBand = FooterBarHeight;

    /// <summary>A button slot, centred in the foot band.</summary>
    public static Rect FooterSlot(Rect window, float width, float x)
    {
        const float height = 38f;
        float y = window.yMax - FooterBand + (FooterBand - height) / 2f;
        return new Rect(x, y, width, height);
    }

    /// <summary>A window: the theme's fill and outline, at the whole window rect (margin is 0).</summary>
    public static void Window(Rect rect)
    {
        Rounded.WindowBackground(rect, Corners.All);
    }

    /// <summary>A panel with the series' 30 px title strip; returns the room inside it.</summary>
    public static Rect TitledPanel(Rect rect, string title, Texture icon, out Rect bar)
    {
        return CoreWidgets.Panel(rect, title, icon, out bar, 0);
    }

    /// <summary>A panel: the lighter surface with a dark outline; returns the room inside it.</summary>
    public static Rect Panel(Rect rect, float pad = Pad)
    {
        Surface(rect, Theme.BGLight);
        return GenUI.ContractedBy(rect, pad);
    }

    /// <summary>The edge every panel carries: light enough to read on the window's black.</summary>
    public static readonly Color PanelEdge = Color.Lerp(Theme.BGLight, Theme.HighlightGray, 0.45f);

    /// <summary>A block of the given colour with its own edge; the edge defaults to the series' BGDark.</summary>
    public static void Surface(Rect rect, Color fill, Color? edge = null, Corners corners = Corners.All)
    {
        Rounded.BeginBatch();
        try
        {
            Rounded.Fill(rect, fill, corners);
            Rounded.Border(rect, edge ?? PanelEdge, corners);
        }
        finally
        {
            Rounded.EndBatch();
        }
    }

    /// <summary>
    /// A completed click on a slot, taken straight from the event.
    ///
    /// <c>Widgets.ButtonInvisible</c> is <c>GUI.Button</c>, which only fires when it saw the matching
    /// mouse-down; on the ideo preset page the scroll view above the foot swallows that down, so the
    /// page's own buttons never advanced and the colony flow looked frozen. The release is used
    /// instead - it is the press the player means either way.
    /// </summary>
    public static bool Click(Rect rect)
    {
        Event current = Event.current;
        if (current == null || current.rawType != EventType.MouseUp || current.button != 0)
        {
            return false;
        }
        // rawType, not type: by the time the foot draws, whatever widget is in front of it has
        // normally already called Use() and left only the raw release behind.
        // Mouse.IsOver, not rect.Contains: it applies the UI scale the same way the hover does.
        if (!Mouse.IsOver(rect))
        {
            return false;
        }
        current.Use();
        return true;
    }

    /// <summary>
    /// The series' button: near-black face, dark outline that eases into the accent on hover, a soft
    /// wash while hovered, its words centered. On a panel it reads as a chip, which is what the
    /// author's menu does.
    /// </summary>
    public static bool Chip(Rect rect, string label, Texture icon = null, bool enabled = true, string tip = null, float iconSize = 18f, bool clickable = true)
    {
        bool over = enabled && Mouse.IsOver(rect);
        float hover = ThemeMotion.Hover(rect, 51221, over);
        Color accent = Theme.HighlightGray;
        // The series' own button: a face lifted 14% off BG with a 138 grey edge. A BGDark edge on a
        // BG window is a seven-point difference and reads as a hole, which is why these looked like
        // labels before.
        Rounded.BeginBatch();
        try
        {
            Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.HighlightGray, 0.14f + 0.06f * hover));
            Rounded.Border(rect, Theme.HighlightGray);
            if (hover > 0f)
            {
                Rounded.Fill(GenUI.ContractedBy(rect, 2f), new Color(1f, 1f, 1f, 0.05f * hover));
            }
        }
        finally
        {
            Rounded.EndBatch();
        }
        DrawLabel(rect, label, icon, iconSize, enabled ? Color.Lerp(Theme.TextBright, Color.white, hover) : Theme.TextFaint);
        if (!tip.NullOrEmpty() && over)
        {
            CoreWidgets.Tip(rect, label, tip);
        }
        return clickable && enabled && Widgets.ButtonInvisible(rect);
    }

    /// <summary>A chip with its picture and words at the left, for a list of pages or tabs.</summary>
    public static bool ChipLeft(Rect rect, string label, Texture icon, bool selected = false, bool enabled = true, string tip = null, bool clickable = true)
    {
        bool over = enabled && Mouse.IsOver(rect);
        float hover = ThemeMotion.Hover(rect, 51222, over);
        Rounded.BeginBatch();
        try
        {
            Rounded.Fill(rect, selected
                ? Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.30f)
                : Color.Lerp(Theme.BG, Theme.HighlightGray, 0.14f + 0.06f * hover));
            Rounded.Border(rect, selected ? Theme.HighlightGreen : Theme.HighlightGray);
            if (hover > 0f && !selected)
            {
                Rounded.Fill(GenUI.ContractedBy(rect, 2f), new Color(1f, 1f, 1f, 0.05f * hover));
            }
        }
        finally
        {
            Rounded.EndBatch();
        }
        Color color = !enabled ? Theme.TextFaint : selected ? Theme.TextGreen : Color.Lerp(Theme.TextBright, Color.white, hover);
        float x = rect.x + 10f;
        if (icon != null)
        {
            GUI.color = selected ? Color.white : Theme.TextDim;
            GUI.DrawTexture(new Rect(x, Mathf.Round(rect.center.y - 10f), 20f, 20f), icon);
            GUI.color = Color.white;
            x += 28f;
        }
        Theme.LabelTruncated(new Rect(x, rect.y, rect.xMax - x - 8f, rect.height), label, TextAnchor.MiddleLeft, color);
        if (!tip.NullOrEmpty() && over)
        {
            CoreWidgets.Tip(rect, label, tip);
        }
        return clickable && enabled && Widgets.ButtonInvisible(rect);
    }

    /// <summary>The one action that moves on: the theme's raised green button.</summary>
    public static bool Primary(Rect rect, string label, Texture icon = null, bool enabled = true, string tip = null)
    {
        return CoreWidgets.Button(rect, label, icon, Theme.HighlightGreen, enabled, tip, GameFont.Small, null, false, true);
    }

    public static void DrawLabel(Rect rect, string label, Texture icon, float iconSize, Color color)
    {
        float textWidth = CoreWidgets.Width(label, GameFont.Small);
        float total = (icon != null ? iconSize + 6f : 0f) + Mathf.Min(textWidth, rect.width - 24f);
        float x = Mathf.Round(rect.center.x - total / 2f);
        if (icon != null)
        {
            GUI.color = color;
            CoreWidgets.DrawIcon(new Rect(x, Mathf.Round(rect.center.y - iconSize / 2f), iconSize, iconSize), icon);
            GUI.color = Color.white;
            x += iconSize + 6f;
        }
        if (!label.NullOrEmpty())
        {
            float room = rect.xMax - x - 8f;
            // A narrow chip shrinks its words instead of turning them into "…": the page's own
            // short buttons are 60 px wide and a "高…" is worse than a smaller "高级".
            GameFont font = CoreWidgets.Width(label, GameFont.Small) > room ? GameFont.Tiny : GameFont.Small;
            Theme.LabelTruncated(new Rect(x, rect.y, room, rect.height), label, TextAnchor.MiddleLeft, color, font);
        }
    }

    /// <summary>
    /// A label and a tick on one row. The tick sits at the row's right end when there is room; on a
    /// tight row (the game's own toggles can be 60 px wide) it goes first and the words follow, the
    /// way the game lays a checkbox out, so a short label is never turned into "…".
    /// </summary>
    public static bool TickRow(Rect rect, string label, ref bool on, string tip = null)
    {
        bool over = Mouse.IsOver(rect);
        if (over)
        {
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.045f));
        }
        bool tight = rect.width < CoreWidgets.Width(label, GameFont.Small) + 56f;
        Rect tick = tight
            ? new Rect(rect.x + 2f, Mathf.Round(rect.center.y - 11f), 22f, 22f)
            : new Rect(rect.xMax - 38f, Mathf.Round(rect.center.y - 11f), 22f, 22f);
        Rect text = tight
            ? new Rect(tick.xMax + 8f, rect.y, rect.xMax - tick.xMax - 6f, rect.height)
            : new Rect(rect.x + 2f, rect.y, rect.width - 46f, rect.height);
        // An unticked box is BGDark on a BGLight panel; a frame keeps it visible either way.
        Rounded.Fill(tick.ExpandedBy(2f), Theme.BG);
        Rounded.Border(tick.ExpandedBy(2f), Theme.HighlightGray);
        // A short row shrinks its words instead of ending them with "…" (the game's own toggles are
        // about 70 px wide and a "展示…" tells nobody anything).
        GameFont font = CoreWidgets.Width(label, GameFont.Small) > text.width ? GameFont.Tiny : GameFont.Small;
        Theme.LabelTruncated(text, label, TextAnchor.MiddleLeft, Theme.TextBright, font);
        bool? set = CoreWidgets.Tick(tick, label, on, Theme.HighlightGreen, true, false, false, -1f, label, tip);
        if (set.HasValue)
        {
            on = set.Value;
            return true;
        }
        return false;
    }

    public static void Caption(Rect rect, string text)
    {
        Theme.LabelTruncated(rect, text, TextAnchor.MiddleLeft, Theme.TextDim);
    }

    /// <summary>
    /// A strip of the theme's surface along the bottom of a window, so the chips of its foot read as
    /// buttons instead of floating on the window's own fill.
    ///
    /// The strip is as wide as the window, so filling it also paints over the window's own outline
    /// along the bottom three sides; without putting that outline back the window looks as if its
    /// frame were cut off at the foot.
    /// </summary>
    public static void FooterBar(Rect window, float height = 58f)
    {
        Rect bar = new Rect(window.x, window.yMax - height, window.width, height);
        Rounded.Fill(bar, Theme.BGLight, Corners.Bottom);
        Rounded.Fill(new Rect(bar.x + 1f, bar.y, bar.width - 2f, 1f), Theme.BGDark);
        Rounded.WindowBorder(window, Corners.All);
    }

    /// <summary>Where a page's body is, and where its footer is.</summary>
    public static Rect Body(Rect window, out Rect footer)
    {
        footer = new Rect(window.x, window.yMax - FooterHeight - Pad, window.width, FooterHeight);
        return new Rect(window.x, window.y, window.width, window.height - FooterHeight - Pad * 2f);
    }

    /// <summary>
    /// A radio button in the theme's own shapes: the game draws a white ring, which reads as a
    /// different widget from every other control on the page.
    /// </summary>
    public static void Radio(Rect rect, bool chosen, bool disabled)
    {
        Color edge = disabled ? Color.Lerp(Theme.BGLight, Theme.HighlightGray, 0.5f) : Theme.HighlightGray;
        Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.HighlightGray, 0.12f));
        Rounded.Border(rect, edge);
        if (!chosen)
        {
            return;
        }
        Rounded.Fill(GenUI.ContractedBy(rect, 6f), disabled ? edge : Theme.HighlightGreen);
    }
}
