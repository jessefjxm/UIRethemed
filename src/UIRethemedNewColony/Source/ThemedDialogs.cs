using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>On only while one of the new colony's dialogs draws.</summary>
internal static class DialogScope
{
    public static bool On;
}

/// <summary>
/// The dialogs the new colony flow opens: the game's own confirmations, the advanced world settings
/// and the faction list opened from the starting site. The theme draws their window and their foot and
/// gives them a margin; every row, radio and button inside is still the game's.
/// </summary>
internal static class DialogFrame
{
    public const float TitleHeight = 40f;
    public const float Pad = 14f;
    public const float FooterRoom = 56f;

    public static bool Themed(Window window)
    {
        if (!NewColonyTab.On)
        {
            return false;
        }
        return window is Dialog_MessageBox || window is Dialog_AdvancedGameConfig ||
               window is Dialog_FactionDuringLanding || window is Dialog_AnomalySettings;
    }

    /// <summary>Patches a dialog's own drawing, by hand, so one bad type cannot take the rest down.</summary>
    public static void Apply(Harmony harmony)
    {
        MethodInfo margin = AccessTools.PropertyGetter(typeof(Window), "Margin");
        if (margin != null)
        {
            harmony.Patch(margin, null, new HarmonyMethod(typeof(DialogFrame), nameof(MarginPostfix)));
        }

        foreach (string typeName in new[]
                 {
                     "Verse.Dialog_MessageBox", "RimWorld.Dialog_AdvancedGameConfig",
                     "RimWorld.Dialog_FactionDuringLanding", "RimWorld.Dialog_AnomalySettings"
                 })
        {
            Type type = AccessTools.TypeByName(typeName);
            MethodInfo method = type == null ? null : AccessTools.Method(type, "DoWindowContents");
            if (method == null)
            {
                Log.Warning("[UI Rethemed - New Colony] " + type.Name + " has no DoWindowContents; left as it is.");
                continue;
            }
            try
            {
                // Five positional args: prefix, postfix, transpiler, finalizer. Passing the
                // finalizer in the transpiler slot makes Harmony NRE while reading the IL.
                harmony.Patch(method,
                    new HarmonyMethod(typeof(DialogFrame), nameof(DialogFrame.FramePrefix)),
                    null, null,
                    new HarmonyMethod(typeof(DialogFrame), nameof(DialogFrame.FrameFinalizer)));
                Log.Message("[UI Rethemed - New Colony] themed dialog " + type.Name);
            }
            catch (Exception ex)
            {
                Log.Error("[UI Rethemed - New Colony] could not theme " + type.Name + ": " + ex);
            }
        }

        // The notice column of the world-settings dialog is the third one; at the game's own 700 px it
        // is about 120 px wide, so every warning ended in an ellipsis. The faction list is a fixed
        // 684 px tall whatever it holds, which left a black band under the last row.
        SizeOf(harmony, "RimWorld.Dialog_AdvancedGameConfig", nameof(AdvancedSize));
    }

    private static void SizeOf(Harmony harmony, string typeName, string postfix)
    {
        Type type = AccessTools.TypeByName(typeName);
        MethodInfo getter = type == null ? null : AccessTools.PropertyGetter(type, "InitialSize");
        if (getter == null)
        {
            return;
        }
        try
        {
            harmony.Patch(getter, null, new HarmonyMethod(typeof(DialogFrame), postfix));
        }
        catch (Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] could not size " + typeName + ": " + ex);
        }
    }

    /// <summary>The world settings need a fourth of a window more for their notice column.</summary>
    public static void AdvancedSize(ref Vector2 __result)
    {
        if (!NewColonyTab.On)
        {
            return;
        }
        __result = new Vector2(Mathf.Max(__result.x, 880f), __result.y);
    }

    /// <summary>How many factions the list will draw, by the same rule it uses.</summary>
    internal static int FactionRows()
    {
        try
        {
            bool showAll = false;
            Type utility = AccessTools.TypeByName("RimWorld.FactionUIUtility");
            FieldInfo field = utility == null ? null : AccessTools.Field(utility, "showAll");
            if (field != null && Prefs.DevMode)
            {
                showAll = Convert.ToBoolean(field.GetValue(null));
            }
            int count = 0;
            foreach (Faction faction in Find.FactionManager.AllFactionsInViewOrder)
            {
                if ((!faction.IsPlayer && !faction.Hidden) || showAll)
                {
                    count++;
                }
            }
            return count;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return 0;
        }
    }

    /// <summary>
    /// FactionUIUtility draws its scroll view from the group's own corner, so its scroll bar sat on
    /// the panel's border. Narrowing the rect it is handed brings the bar inside the panel.
    /// </summary>
    public const float FooterHeight = 58f;
    public const float SidePad = 16f;

    /// <summary>
    /// Surface, 40 px title strip and a 58 px foot, the same furniture every themed page has. The
    /// dialogs lay their own content out, so this also hands back the rect that is left for it.
    /// </summary>
    public static void Shell(Window window, Rect rect, out Rect body, out Rect foot)
    {
        SeriesUi.Window(rect);
        string title = window is Dialog_MessageBox box && !box.title.NullOrEmpty()
            ? box.title
            : window is Dialog_MessageBox ? "Confirm".Translate().ToString() : TitleFor(window);
        CoreWidgets.TitleBar(new Rect(rect.x, rect.y, rect.width, TitleHeight), IconFor(window),
            title, 1f, () => window.Close(), null, null, 0f);
        SeriesUi.FooterBar(rect, FooterHeight);
        foot = new Rect(rect.x + SidePad, rect.yMax - FooterHeight, rect.width - SidePad * 2f, FooterHeight);
        body = new Rect(rect.x + SidePad, rect.y + TitleHeight + 12f, rect.width - SidePad * 2f,
            rect.height - TitleHeight - FooterHeight - 24f);
    }

    private static Texture IconFor(Window window)
    {
        if (window is Dialog_AdvancedGameConfig)
        {
            return CoreWidgets.Icon("sliders");
        }
        if (window is Dialog_FactionDuringLanding)
        {
            return CoreWidgets.Icon("users");
        }
        return CoreWidgets.Icon("chat-text");
    }

    /// <summary>A centred button at the bottom of the foot; the height is the bar's, so it sits level.</summary>
    public static bool Foot(Window window, Rect foot, string label, float width, bool primary)
    {
        // 46 px above the bottom edge: the window's rounded corner needs the room, or the button pokes
        // out of the surface (it read as if the frame had been cut away).
        Rect slot = new Rect(foot.center.x - width / 2f, foot.yMax - 46f, width, 38f);
        if (!(primary ? SeriesUi.Primary(slot, label) : SeriesUi.Chip(slot, label)))
        {
            return false;
        }
        window.Close();
        return true;
    }

    public static void MarginPostfix(Window __instance, ref float __result)
    {
        if (Themed(__instance))
        {
            __result = 0f;
        }
    }

    public static void PostOpenPostfix(Window __instance)
    {
        if (Themed(__instance))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
        }
    }

    /// <summary>Set for the dialog whose own title the theme's title bar replaces.</summary>
    internal static bool SwallowLabel;

    public static bool FramePrefix(Window __instance, ref Rect inRect)
    {
        if (!Themed(__instance))
        {
            return true;
        }
        __instance.doWindowBackground = false;
        __instance.doCloseX = false;
        __instance.doCloseButton = false;
        try
        {
            DialogScope.On = true;
            Failsafe.Watch();
            Rect body;
            Rect foot;
            Shell(__instance, inRect, out body, out foot);
            if (__instance is Dialog_MessageBox box)
            {
                MessageBox(box, body, foot);
                return false;
            }
            if (__instance is Dialog_AdvancedGameConfig config)
            {
                AdvancedSettings(config, body, foot);
                return false;
            }
            // The faction list keeps the game's own rows: it is a scroll view of many custom cells,
            // so the content is moved under the title bar rather than redrawn.
            if (__instance is Dialog_AnomalySettings)
            {
                // It draws its own title, radios, sliders and two buttons: the theme puts the window
                // and its title bar around them and moves the body below, and its own title label is
                // swallowed or the dialog would show two. No foot band - its Accept button sits at
                // the body's own bottom edge.
                __instance.doCloseX = false;
                SeriesUi.Window(inRect);
                CoreWidgets.TitleBar(new Rect(inRect.x, inRect.y, inRect.width, TitleHeight),
                    CoreWidgets.Icon("sliders"), "AnomalySettings".Translate().ToString(), 1f,
                    () => __instance.Close(), null, null, 0f);
                SwallowLabel = true;
                // The dialog still does `yMin += LineHeight + 10` after its own title, so the body
                // starts that much higher: the space the swallowed title would have taken is exactly
                // what left the hole under the title bar.
                float eaten = Text.LineHeight + 10f;
                inRect = new Rect(inRect.x + SidePad, inRect.y + TitleHeight + 8f - eaten,
                    inRect.width - SidePad * 2f, inRect.height - TitleHeight - 20f + eaten);
                return true;
            }
            if (__instance is Dialog_FactionDuringLanding faction)
            {
                // The list draws from the group's own corner: a 50 px caption strip, one text line,
                // then 80 px a row, and it stops at (rect height - CloseButSize). The theme gives it a
                // plate from the title bar to the foot band, paints the column headings over the
                // game's caption strip once the list is drawn (FactionBar), and gives the window the
                // exact height the rows need, so a short list has no scroll bar to sit anywhere.
                Rect window = inRect;
                Rect plate = new Rect(8f, TitleHeight + 2f, window.width - 16f,
                    window.height - TitleHeight - FooterHeight - 6f);
                Rounded.Fill(plate, Theme.BGLight);
                Rounded.Border(plate, Theme.HighlightGray);
                FactionBar.Remember(faction, window, plate);
                // The list stops at (height - CloseButSize), so handing it the window minus 26 px puts
                // its bottom just inside the plate instead of leaving a sliver of content below it.
                inRect = new Rect(0f, 0f, window.width, window.height - 26f);
                Foot(__instance, foot, "Close".Translate().ToString(), 180f, false);
                return true;
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] dialog frame failed: " + ex);
            Failsafe.Caught(ex);
            DialogScope.On = false;
            return true;
        }
    }


    /// <summary>
    /// A message box with room to breathe: the words get a margin of their own and the buttons sit in
    /// the foot, level with each other.
    /// </summary>
    private static void MessageBox(Dialog_MessageBox box, Rect body, Rect foot)
    {
        Color old = GUI.color;
        float buttons = 0f;
        Rect text = new Rect(body.x + 4f, body.y + 2f, body.width - 8f, body.height);
        if (box.image != null)
        {
            float ratio = (float)box.image.width / box.image.height;
            float w = 270f * ratio;
            GUI.DrawTexture(new Rect(body.center.x - w / 2f, text.y, w, 270f), box.image);
            text.y += 280f;
            text.height -= 280f;
        }
        text.height -= 8f;
        // Short texts get a plain label: a scrollbar next to two lines looks broken.
        float needed = Text.CalcHeight(box.text, text.width - 16f);
        if (needed <= text.height + 1f)
        {
            Widgets.Label(new Rect(text.x, text.y, text.width - 16f, text.height), box.text);
        }
        else
        {
            Vector2 scroll = MessageBoxScroll.Get(box);
            Widgets.LabelScrollable(text, box.text, ref scroll, false, false);
            MessageBoxScroll.Set(box, scroll);
        }

        string a = box.buttonAText;
        float aw = 180f;
        Rect aRect = new Rect(foot.xMax - aw, foot.y + (foot.height - 38f) / 2f, aw, 38f);
        if (!a.NullOrEmpty())
        {
            buttons += 1f;
            bool expired = MessageBoxScroll.DelayExpired(box);
            string label = expired ? a : a + "(" + Mathf.Ceil(MessageBoxScroll.TimeLeft(box)).ToString("F0") + ")";
            bool hit = box.buttonADestructive
                ? Destructive(aRect, label, expired)
                : SeriesUi.Primary(aRect, label);
            if (hit && expired)
            {
                box.buttonAAction?.Invoke();
                box.Close();
            }
        }
        if (!box.buttonBText.NullOrEmpty())
        {
            Rect bRect = new Rect(foot.x, foot.y + (foot.height - 38f) / 2f, 180f, 38f);
            if (SeriesUi.Chip(bRect, box.buttonBText))
            {
                box.buttonBAction?.Invoke();
                box.Close();
            }
            buttons += 1f;
        }
        if (!box.buttonCText.NullOrEmpty())
        {
            Rect cRect = new Rect(foot.center.x - 90f, foot.y + (foot.height - 38f) / 2f, 180f, 38f);
            if (SeriesUi.Chip(cRect, box.buttonCText))
            {
                box.buttonCAction?.Invoke();
                if (box.buttonCClose)
                {
                    box.Close();
                }
            }
        }
    }

    /// <summary>A button that throws something away: the theme's own red accent, not a washed chip.</summary>
    private static bool Destructive(Rect rect, string label, bool expired)
    {
        return CoreWidgets.Button(rect, label, null, Theme.TextRed, expired, null, GameFont.Small, null, false, true);
    }

    /// <summary>
    /// The world settings, laid out again in the theme's own sections: a header with the series'
    /// rule on each side, then rows with a radio, a label and the value on the right.
    /// </summary>
    private static void AdvancedSettings(Dialog_AdvancedGameConfig dialog, Rect body, Rect foot)
    {
        float col = Mathf.Min(300f, body.width * 0.45f);
        Rect left = new Rect(body.x, body.y, col, body.height);
        Rect right = new Rect(left.xMax + 18f, body.y, Mathf.Min(210f, body.width - col - 18f), body.height);
        Rect note = right.width > 0f
            ? new Rect(right.xMax + 18f, body.y, Mathf.Max(0f, body.xMax - right.xMax - 18f), body.height)
            : Rect.zero;

        float y = left.y;
        Theme.SectionHeader(ref y, left.x, left.width, "MapSize".Translate().ToString());
        int index = 0;
        foreach (int size in Dialog_AdvancedGameConfig.MapSizes)
        {
            string group = SizeGroup(size);
            if (!group.NullOrEmpty())
            {
                Theme.LabelTruncated(new Rect(left.x + 2f, y, left.width - 4f, 22f), group, TextAnchor.MiddleLeft, Theme.TextDim);
                y += 22f;
            }
            if (RadioRow(new Rect(left.x, y, left.width, 28f), "MapSizeDesc".Translate(size, size * size).ToString(),
                    Find.GameInitData.mapSize == size, index++ % 2 == 1))
            {
                Find.GameInitData.mapSize = size;
            }
            y += 28f;
        }
        if (Prefs.TestMapSizes)
        {
            foreach (int size in new[] { 350, 400 })
            {
                if (RadioRow(new Rect(left.x, y, left.width, 28f), "MapSizeDesc".Translate(size, size * size).ToString(),
                        Find.GameInitData.mapSize == size, index++ % 2 == 1))
                {
                    Find.GameInitData.mapSize = size;
                }
                y += 28f;
            }
        }

        if (right.width > 0f)
        {
            float ry = right.y;
            Theme.SectionHeader(ref ry, right.x, right.width,
                "MapStartSeason".Translate().ToString().TrimEnd(':', '：'));
            var seasons = new (Season season, string label)[]
            {
                (Season.Undefined, "MapStartSeasonDefault".Translate().ToString()),
                (Season.Spring, Season.Spring.LabelCap().ToString()),
                (Season.Summer, Season.Summer.LabelCap().ToString()),
                (Season.Fall, Season.Fall.LabelCap().ToString()),
                (Season.Winter, Season.Winter.LabelCap().ToString())
            };
            int si = 0;
            foreach (var pair in seasons)
            {
                if (RadioRow(new Rect(right.x, ry, right.width, 28f), pair.label,
                        Find.GameInitData.startingSeason == pair.season, si++ % 2 == 1))
                {
                    Find.GameInitData.startingSeason = pair.season;
                }
                ry += 28f;
            }
        }

        if (note.width > 0f)
        {
            float ny = note.y;
            Theme.SectionHeader(ref ny, note.x, note.width, "Notice".Translate().ToString());
            string warn = null;
            if (Find.GameInitData.startingSeason == Season.Winter)
            {
                warn = "MapWinterWarning".Translate().ToString();
            }
            if (Find.GameInitData.mapSize > 280)
            {
                warn = (warn.NullOrEmpty() ? string.Empty : warn + "\n\n") + "MapSizePerformanceWarning".Translate();
            }
            // Wrapped, not cut: the warning is a sentence and a "警告：你将在冬…" tells nobody anything.
            Wrapped(new Rect(note.x + 2f, ny, note.width - 4f, Mathf.Max(24f, note.yMax - ny)),
                warn.NullOrEmpty() ? "UIRethemedNewColony_None".Translate().ToString() : warn,
                warn.NullOrEmpty() ? Theme.TextDim : Theme.TextYellow);
        }

        Foot(dialog, foot, "Close".Translate().ToString(), 180f, false);
    }

    /// <summary>A paragraph of the theme's text: left aligned, wrapped, in the given colour.</summary>
    private static void Wrapped(Rect rect, string text, Color color)
    {
        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        bool oldWrap = Text.WordWrap;
        Color oldColor = GUI.color;
        try
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = color;
            Widgets.Label(rect, text);
        }
        finally
        {
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            Text.WordWrap = oldWrap;
            GUI.color = oldColor;
        }
    }

    private static string SizeGroup(int size)
    {
        switch (size)
        {
            case 200: return "MapSizeSmall".Translate().ToString();
            case 250: return "MapSizeMedium".Translate().ToString();
            case 300: return "MapSizeLarge".Translate().ToString();
            case 350: return "MapSizeExtreme".Translate().ToString();
            default: return null;
        }
    }

    /// <summary>One radio row: ring at the left, words after it, a rule between rows.</summary>
    private static bool RadioRow(Rect row, string label, bool selected, bool odd)
    {
        Rounded.Fill(row, selected ? Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.22f)
            : odd ? Color.Lerp(Theme.BGLight, Color.white, 0.03f) : Theme.BGLight);
        if (selected)
        {
            Rounded.Border(row, Theme.HighlightGreen);
        }
        Rect ring = new Rect(row.x + 8f, row.center.y - 8f, 16f, 16f);
        Rounded.Fill(ring, Theme.BG);
        Rounded.Border(ring, selected ? Theme.HighlightGreen : Theme.HighlightGray);
        if (selected)
        {
            Rounded.Fill(ring.ContractedBy(4f), Theme.HighlightGreen);
        }
        Theme.LabelTruncated(new Rect(ring.xMax + 10f, row.y, row.width - 40f, row.height), label,
            TextAnchor.MiddleLeft, selected ? Theme.TextBright : Theme.TextSilver);
        if (!selected)
        {
            Rounded.Fill(new Rect(row.x, row.yMax - 1f, row.width, 1f), Theme.BGDark);
        }
        return Widgets.ButtonInvisible(row);
    }

    public static Exception FrameFinalizer(Window __instance, Exception __exception)
    {
        try
        {
            if (__instance is Dialog_FactionDuringLanding)
            {
                FactionBar.Draw();
            }
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        FactionBar.Drawing = false;
        DialogScope.On = false;
        Theme.Reset();
        return __exception;
    }

    public static string TitleFor(Window window)
    {
        if (window is Dialog_AdvancedGameConfig)
        {
            return "AdvancedSettings".Translate().ToString();
        }
        if (window is Dialog_FactionDuringLanding)
        {
            return "WorldFactionsTab".Translate().ToString();
        }
        return "UIRethemedNewColony_Confirm".Translate().ToString();
    }

    /// <summary>
    /// The window's surface and its foot. These dialogs lay their content out from the window's own
    /// corner (Listing_Standard / absolute rects), so the theme cannot move their content down; the
    /// title bar would be painted over, and it is left for the dialog's own title line.
    /// </summary>
    public static void Begin(Window window, ref Rect rect)
    {
        Failsafe.Watch();
        SeriesUi.Window(rect);
        SeriesUi.FooterBar(rect, FooterRoom);
        // The content of these dialogs is laid out from the window's own corner (Listing_Standard on
        // inRect.AtZero()); a GUI group offset around it breaks their scroll views and matrices, so
        // the frame stays flush and only the surface, the foot and the controls are the theme's.
        DialogScope.On = true;
    }

    public static void Done()
    {
        DialogScope.On = false;
        Theme.Reset();
    }
}

/// <summary>Each dialog keeps its own scroll offset, and the accept button keeps its delay.</summary>
internal static class MessageBoxScroll
{
    private static readonly System.Collections.Generic.Dictionary<int, Vector2> Scrolls =
        new System.Collections.Generic.Dictionary<int, Vector2>();

    private static readonly FieldInfo DelayField =
        AccessTools.Field(typeof(Dialog_MessageBox), "interactionDelay");

    private static readonly FieldInfo CreationField =
        AccessTools.Field(typeof(Dialog_MessageBox), "creationRealTime");

    public static Vector2 Get(Dialog_MessageBox box)
    {
        int key = box.GetHashCode();
        if (!Scrolls.TryGetValue(key, out Vector2 value))
        {
            value = Vector2.zero;
            Scrolls[key] = value;
        }
        return value;
    }

    public static void Set(Dialog_MessageBox box, Vector2 value)
    {
        Scrolls[box.GetHashCode()] = value;
    }

    public static bool DelayExpired(Dialog_MessageBox box)
    {
        return TimeLeft(box) <= 0f;
    }

    public static float TimeLeft(Dialog_MessageBox box)
    {
        try
        {
            float delay = DelayField == null ? 0f : System.Convert.ToSingle(DelayField.GetValue(box));
            float created = CreationField == null ? -1f : System.Convert.ToSingle(CreationField.GetValue(box));
            if (created < 0f)
            {
                return 0f;
            }
            float wait = delay > 0f ? delay : 0.5f;
            return Mathf.Max(0f, wait - (Time.realtimeSinceStartup - created));
        }
        catch
        {
            return 0f;
        }
    }
}

/// <summary>
/// The faction dialog is as tall as the list it draws. FactionUIUtility lays the rows out from the
/// group's corner: 50 px of captions, one text line, 80 px a row, and it stops at
/// (rect height - CloseButSize). With the game's fixed 684 a short list left a band of empty panel
/// under the last row; sizing the window to the rows removes it without touching their drawing.
/// </summary>
[HarmonyPatch(typeof(Dialog_FactionDuringLanding), "InitialSize", MethodType.Getter)]
internal static class Patch_DialogFaction_InitialSize
{
    // 76 px from the window's top to the first row (50 px caption strip + one text line), the
    // CloseButSize the dialog always subtracts, and the 26 px the themed frame keeps for its foot.
    // With the window at this height the rows fill the plate exactly and no scroll bar is needed.
    private const float Above = 76f + 40f + 26f;

    private static void Postfix(ref Vector2 __result)
    {
        if (!NewColonyTab.On)
        {
            return;
        }
        try
        {
            int rows = DialogFrame.FactionRows();
            if (rows <= 0)
            {
                return;
            }
            float height = Above + rows * 80f;
            // A list that fits the screen should not get a scroll bar just because the game's own
            // window was 684 tall; only the screen limits it. Past that the list scrolls, as before.
            float max = UI.screenHeight - 110f;
            __result = new Vector2(__result.x, Mathf.Clamp(height, 380f, Mathf.Max(380f, max)));
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }
}

/// <summary>
/// FactionUIUtility lays its scroll view out from the group's own corner, so its scroll bar landed on
/// the panel's border. The theme draws its own bar (FactionBar) and hides the game's; handing the
/// list a narrower rect keeps the rows clear of the theme's bar. It lives out here rather than beside
/// the dialog's own parts because a nested patched class is easy to leave out.
/// </summary>
[HarmonyPatch(typeof(FactionUIUtility), nameof(FactionUIUtility.DoWindowContents))]
internal static class Patch_FactionUIUtility_FillRect
{
    private static void Prefix(ref Rect fillRect)
    {
        if (!NewColonyTab.On)
        {
            return;
        }
        try
        {
            // The theme's bar sits 8 px inside the plate's right edge and is 12 px wide; the rows
            // stop 36 px before the window's right edge so nothing runs under it.
            FactionBar.Drawing = true;
            fillRect = new Rect(fillRect.x, fillRect.y, Mathf.Max(200f, fillRect.width - 36f), fillRect.height);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }

    private static void Postfix()
    {
        FactionBar.Drawing = false;
    }
}

/// <summary>
/// The list's own rows are drawn by the game; only its scroll bar is replaced by the theme's, so the
/// game's bar is switched off for exactly that one scroll view.
/// </summary>
[HarmonyPatch(typeof(Widgets), "BeginScrollView")]
internal static class Patch_Widgets_BeginScrollView
{
    private static void Prefix(ref bool showScrollbars)
    {
        if (FactionBar.Drawing && DialogScope.On)
        {
            showScrollbars = false;
        }
    }
}

/// <summary>
/// The rows' alternating tint stops where the view rect stops; the theme's bar is further right, so
/// that tint is widened to reach the plate's edge instead of ending in a seam under the bar.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawLightHighlight))]
internal static class Patch_Widgets_DrawLightHighlight_Faction
{
    private static void Prefix(ref Rect rect)
    {
        if (FactionBar.Drawing)
        {
            rect.width += 40f;
        }
    }
}

/// <summary>
/// The faction list's header row and its scroll bar. The game's caption strip ("EnemyOf" and an empty
/// bar) is painted over after the list has drawn, with the theme's secondary headings spread over the
/// columns; the bar is drawn from the plate's own top edge, inside its right border, and drives the
/// list's own scroll position.
/// </summary>
internal static class FactionBar
{
    private const float BarWidth = 12f;
    private const float BarInset = 8f;
    private const float BarTop = 6f;

    /// <summary>True only while FactionUIUtility draws, so the game's scroll bar can be skipped.</summary>
    internal static bool Drawing;

    private static bool pending;
    private static Dialog_FactionDuringLanding dialog;
    private static Rect window;
    private static Rect plate;
    private static bool dragging;
    private static float grab;

    private static readonly FieldInfo ScrollField =
        AccessTools.Field(typeof(Dialog_FactionDuringLanding), "scrollPosition");

    private static readonly FieldInfo HeightField =
        AccessTools.Field(typeof(Dialog_FactionDuringLanding), "scrollViewHeight");

    public static void Remember(Dialog_FactionDuringLanding instance, Rect windowRect, Rect plateRect)
    {
        dialog = instance;
        window = windowRect;
        plate = plateRect;
        pending = true;
        Drawing = false;
    }

    public static void Draw()
    {
        if (!pending || dialog == null || ScrollField == null || HeightField == null)
        {
            pending = false;
            return;
        }
        pending = false;
        Drawing = false;

        Rect head = new Rect(plate.x + 1f, plate.y + 1f, plate.width - 2f, 33f);
        Rounded.Fill(head, Color.Lerp(Theme.BG, Theme.BGLight, 0.6f));
        // The columns are the ones DrawFactionRow uses: name block (90..390), info (40), ideo (60),
        // relation (70), natural goodwill (54), then the hostile factions. The headings keep those
        // widths; the wide name and enemy headings get the icons, the narrow ones the same band and
        // hairline without one.
        Headings.Secondary(new Rect(plate.x + 6f, head.y, 396f, head.height), "users-three",
            "Factions".Translate().ToString());
        float x = 430f;
        if (ModsConfig.IdeologyActive && !Find.IdeoManager.classicMode)
        {
            Column(new Rect(x, head.y, 62f, head.height), "atom", "Ideo".Translate().ToString());
            x += 62f;
        }
        Column(new Rect(x, head.y, 70f, head.height), "handshake", "Relations".Translate().ToString());
        x += 70f;
        // "Goodwill" needs three words' room plus its icon; the heading is allowed to run a little
        // into the enemy column, which starts where the row's icons do.
        Column(new Rect(x, head.y, 78f, head.height), "heart", "Goodwill".Translate().ToString());
        x += 78f;
        Column(new Rect(x, head.y, Mathf.Max(80f, plate.xMax - 6f - x), head.height), "skull",
            "EnemyOf".Translate().ToString().TrimEnd(':', '：'));
        Rounded.Border(plate, Theme.HighlightGray);
        Bar();
    }

    /// <summary>A heading that is allowed to be narrower than an icon plus its words.</summary>
    private static void Column(Rect rect, string icon, string title)
    {
        Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.BGLight, 0.6f));
        float textX = rect.x + 8f;
        if (icon != null)
        {
            Color old = GUI.color;
            GUI.color = Theme.TextDim;
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.center.y - 8f, 16f, 16f), CoreWidgets.Icon(icon));
            GUI.color = old;
            textX = rect.x + 26f;
        }
        Theme.LabelTruncated(new Rect(textX, rect.y, Mathf.Max(0f, rect.xMax - textX - 4f), rect.height),
            title, TextAnchor.MiddleLeft, Theme.TextBright);
        Rounded.Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Theme.HighlightGray);
    }

    private static void Bar()
    {
        float content = Convert.ToSingle(HeightField.GetValue(dialog));
        // The list's viewport: from the first row to the rect the dialog hands FactionUIUtility
        // (window height - 26 - 40), measured from the window's top.
        float viewH = window.height - 26f - 40f - 76f;
        float trackH = plate.height - BarTop * 2f;
        if (content <= viewH + 0.5f || viewH <= 40f || trackH <= 40f)
        {
            return;
        }
        Vector2 pos = (Vector2)ScrollField.GetValue(dialog);
        float thumbH = Mathf.Min(trackH, Mathf.Max(30f, Mathf.Round(trackH * viewH / content)));
        float span = Mathf.Max(0.01f, content - viewH);
        float t = Mathf.Clamp01(pos.y / span);
        Rect track = new Rect(plate.xMax - BarInset - BarWidth, plate.y + BarTop, BarWidth, trackH);
        Rect thumb = new Rect(track.x, track.y + (trackH - thumbH) * t, BarWidth, thumbH);
        Rounded.Fill(track, Theme.BGDark);
        Rounded.Fill(thumb, Color.Lerp(Theme.HighlightGray, Theme.BGLight, 0.2f));
        Rounded.Border(thumb, Theme.HighlightGray);

        // The game's bar is off for this list, so this one has to drag it too. The list's own scroll
        // position is the only state: the thumb is a view of it, never a second copy.
        Event e = Event.current;
        if (e == null)
        {
            return;
        }
        Rect hit = new Rect(track.x - 4f, track.y, track.width + 8f, track.height);
        if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
        {
            if (thumb.Contains(e.mousePosition))
            {
                dragging = true;
                grab = e.mousePosition.y - thumb.y;
            }
            else
            {
                pos.y = Mathf.Clamp01((e.mousePosition.y - track.y - thumbH / 2f) / Mathf.Max(1f, trackH - thumbH)) * span;
                ScrollField.SetValue(dialog, pos);
            }
            e.Use();
        }
        else if (dragging && e.type == EventType.MouseDrag && e.button == 0)
        {
            float y = e.mousePosition.y - grab - track.y;
            pos.y = Mathf.Clamp01(y / Mathf.Max(1f, trackH - thumbH)) * span;
            ScrollField.SetValue(dialog, pos);
            e.Use();
        }
        else if (e.type == EventType.MouseUp)
        {
            dragging = false;
        }
    }
}
