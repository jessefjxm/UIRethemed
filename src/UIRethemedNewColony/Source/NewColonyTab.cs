using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// On only while one of the new colony's pages draws.
/// </summary>
internal static class NewColonyScope
{
    public static bool On;
}

/// <summary>
/// The new colony's pages: one window, one title bar, the game's own content on top, and the game's
/// own buttons and ticks in the theme's look while a page draws. The pages are patched at runtime by
/// name, because the ideology pages only exist with that expansion.
/// </summary>
[StaticConstructorOnStartup]
internal static class NewColonyTab
{
    public const string Part = "New colony";

    private const float TitleHeight = 40f;

    private static readonly Dictionary<string, string> PageIcons = new Dictionary<string, string>
    {
        { "RimWorld.Page_SelectScenario", "scroll" },
        { "RimWorld.Page_SelectStoryteller", "dice-five" },
        { "RimWorld.Page_SelectStorytellerInGame", "dice-five" },
        { "RimWorld.Page_CreateWorldParams", "planet" },
        { "RimWorld.Page_ConfigureStartingPawns", "users-three" },
        { "RimWorld.Page_ChooseIdeoPreset", "church" },
        { "RimWorld.Page_ConfigureIdeo", "church" },
        { "RimWorld.Page_ConfigureFluidIdeo", "church" }
    };

    /// <summary>
    /// The starting site page is the world map with a strip of buttons at the foot of the screen: it
    /// has no window of its own, so only its buttons are themed, not a window drawn over the planet.
    /// </summary>
    private static readonly string[] BarPages = { "RimWorld.Page_SelectStartingSite" };

    private static readonly Dictionary<Type, Texture2D> IconCache = new Dictionary<Type, Texture2D>();
    private static readonly HashSet<Type> Pages = new HashSet<Type>();

    private static float openedAt;
    private static string lastTitle;

    private static UIRethemedNewColonySettings Settings => UIRethemedNewColonyMod.Settings;

    public static bool On => Settings != null && Settings.newColony && !Failsafe.Failed(Part);

    private static float Age
    {
        get
        {
            if (!ThemeMotion.On)
            {
                return float.MaxValue;
            }
            return ThemeMotion.Now - openedAt;
        }
    }

    /// <summary>
    /// Patches each page's own drawing: the shell is drawn before it and the scope is closed after
    /// it, so the page's content and every button inside it come out themed. Each page is patched on
    /// its own, so one page that changes shape only leaves itself alone.
    /// </summary>
    public static void PatchPages(Harmony harmony)
    {
        MethodInfo shell = AccessTools.Method(typeof(NewColonyTab), nameof(ShellPrefix));
        MethodInfo bar = AccessTools.Method(typeof(NewColonyTab), nameof(BarPrefix));
        MethodInfo finalizer = AccessTools.Method(typeof(NewColonyTab), nameof(ScopeFinalizer));
        foreach (KeyValuePair<string, string> page in PageIcons)
        {
            PatchOne(harmony, page.Key, "DoWindowContents", shell, finalizer);
        }
        foreach (string name in BarPages)
        {
            PatchOne(harmony, name, "ExtraOnGUI", bar, finalizer);
        }
        Log.Message("[UI Rethemed - New Colony] theming " + Pages.Count + " pages of the new colony.");
    }

    private static void PatchOne(Harmony harmony, string name, string methodName, MethodInfo prefix, MethodInfo finalizer)
    {
        Type type = AccessTools.TypeByName(name);
        if (type == null)
        {
            return;
        }
        try
        {
            MethodInfo method = AccessTools.DeclaredMethod(type, methodName);
            if (method == null)
            {
                Log.Warning("[UI Rethemed - New Colony] " + name + " has no " + methodName + " of its own; left as it is.");
                return;
            }
            harmony.Patch(method, new HarmonyMethod(prefix), null, null, new HarmonyMethod(finalizer));
            Pages.Add(type);
        }
        catch (Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] could not patch " + name + ": " + ex);
        }
    }

    public static bool IsThemed(Window window)
    {
        return On && window != null && Pages.Contains(window.GetType());
    }

    private static bool ShellPrefix(Window __instance, Rect __0)
    {
        if (!IsThemed(__instance))
        {
            return true;
        }
        __instance.doWindowBackground = false;
        try
        {
            Draw(__instance, __0);
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            NewColonyScope.On = false;
            __instance.doWindowBackground = true;
            return true;
        }
    }

    private static bool BarPrefix(Window __instance)
    {
        if (!IsThemed(__instance))
        {
            return true;
        }
        NewColonyScope.On = true;
        return true;
    }

    private static Exception ScopeFinalizer(Exception __exception)
    {
        Done();
        return __exception;
    }

    public static Rect LastWindow;

    public static void Draw(Window window, Rect rect)
    {
        Failsafe.Watch();
        LastWindow = rect;
        SeriesUi.Window(rect);
        Page page = window as Page;
        if (page != null && !(page is Page_ConfigureStartingPawns))
        {
            Rect main = PageMain(page, rect);
            if (main.width > 40f && main.height > 40f)
            {
                // Two levels, like the author's own pages: the body is the dark surface and anything
                // the page puts inside it (cards, blocks, lists) is the lighter panel on top.
                //
                // The character page is the exception: its cards and blocks are all pinned to the
                // same grid, and a page-wide plate behind them only showed a border just above their
                // tops, which read as the three panels pressing down on a panel of no meaning. There
                // the window's own black is the body.
                Rect surface = main.ExpandedBy(SeriesUi.Pad);
                Rounded.Fill(surface, Theme.BG);
                Rounded.Border(surface, Theme.HighlightGray);
            }
        }
        string title = page != null ? page.PageTitle : null;
        if (title.NullOrEmpty())
        {
            title = "UIRethemedNewColony_Title".Translate().ToString();
        }
        if (title != lastTitle)
        {
            lastTitle = title;
            openedAt = ThemeMotion.Now;
        }
        CoreWidgets.TitleBar(new Rect(rect.x, rect.y, rect.width, TitleHeight), IconOf(window.GetType()), title, Age,
            null,
            () => Failsafe.Later(() => Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedNewColonyMod.Instance))),
            "UIRethemedCore_OpenSettings".Translate().ToString(), 0f);
        NewColonyScope.On = true;
        if (window is Page_ConfigureStartingPawns)
        {
            DrawApparelToggles(rect);
        }
    }

    /// <summary>
    /// The two switches the character page keeps for showing headgear and apparel, drawn in the
    /// theme's own ticks at the top right of the content area instead of over the title bar.
    /// </summary>
    private static void DrawApparelToggles(Rect window)
    {
        if (!ModsConfig.IdeologyActive || window.width < 480f)
        {
            return;
        }
        try
        {
            FieldInfo head = AccessTools.Field(typeof(Page_ConfigureStartingPawns), "renderHeadgear");
            FieldInfo clothes = AccessTools.Field(typeof(Page_ConfigureStartingPawns), "renderClothes");
            if (head == null || clothes == null)
            {
                return;
            }
            // The page owns the flags; the theme only draws and flips them.
            // In the title bar's own band, left of the gear and the close button: the page's top right
            // is the theme's, and the switches belong with the window furniture, not over the content.
            Rect box = new Rect(window.xMax - 316f, window.y + 9f, 92f, 24f);
            bool headValue = (bool)head.GetValue(Find.WindowStack.currentlyDrawnWindow);
            bool clothesValue = (bool)clothes.GetValue(Find.WindowStack.currentlyDrawnWindow);
            if (SeriesUi.TickRow(box, "ShowHeadgear".Translate().ToString(), ref headValue))
            {
                head.SetValue(Find.WindowStack.currentlyDrawnWindow, headValue);
            }
            box.x += 104f;
            if (SeriesUi.TickRow(box, "ShowApparel".Translate().ToString(), ref clothesValue))
            {
                clothes.SetValue(Find.WindowStack.currentlyDrawnWindow, clothesValue);
            }
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }

    /// <summary>
    /// The page's own content area, the same rect the page's GetMainRect returns (the patch below
    /// keeps it 12 px inside the window).
    /// </summary>
    public static Rect PageMain(Page page, Rect rect)
    {
        return AccessTools.Method(typeof(Page), "GetMainRect") is MethodInfo method
            ? (Rect)method.Invoke(page, new object[] { rect, 0f, false })
            : rect;
    }

    /// <summary>
    /// The page's foot, drawn at exactly the game's own rects so buttons another mod adds to the
    /// same row (Character Editor does) still line up; only the look is the theme's, and the action
    /// that moves on is the theme's green primary.
    /// </summary>
    public static void Footer(Page page, Rect rect, string nextLabel, string midLabel, System.Action midAct)
    {
        const float w = 150f;
        // 40 in a 58 px band: 9 px above and below, the same on every page.
        const float h = 40f;
        const float pad = 14f;
        // Level in the 58 px foot: same distance above and below the buttons.
        // Level in the window's own foot band. The page hands this method its inset main rect, and
        // measuring from that rect put the themed buttons sixteen pixels above the page's own ones.
        Rect win = LastWindow.width > 100f ? LastWindow : rect;
        // The foot is its own band of the window's surface, with the same 14 px of black above it
        // that the body panels leave: the chips then read as one row on a plate instead of floating
        // on the window's black (the player's "按钮区应该是灰底" note).
        SeriesUi.FooterBar(win);
        float y = win.yMax - SeriesUi.FooterBarHeight + (SeriesUi.FooterBarHeight - h) / 2f;
        Rect slot = new Rect(rect.x + pad, y, w, h);
        if (FootChip(slot, "Back".Translate().ToString()))
        {
            Navigate(page, "CanDoBack", "DoBack");
        }
        if (page is Page_ConfigureStartingPawns)
        {
            // The page paints its own xenotype button at the window's bottom edge; the theme draws
            // both of the character page's side actions in the foot instead, so the whole row shares
            // one height and one line.
            int count = (CharacterEditorBridge.Available ? 1 : 0) + (ModsConfig.BiotechActive ? 1 : 0);
            float left = rect.x + rect.width / 2f - (count * w + (count - 1) * 8f) / 2f;
            if (CharacterEditorBridge.Available)
            {
                if (FootChip(new Rect(left, y, w, h), "角色编辑器"))
                {
                    CharacterEditorBridge.Open();
                }
                left += w + 8f;
            }
            if (ModsConfig.BiotechActive)
            {
                if (FootChip(new Rect(left, y, w, h), "异种人编辑器"))
                {
                    OpenXenotypeEditor(page);
                }
            }
        }
        if (nextLabel != null)
        {
            Rect next = new Rect(rect.x + rect.width - w - pad, y, w, h);
            string label = nextLabel.NullOrEmpty() ? "Next".Translate().ToString() : nextLabel;
            if (FootPrimary(next, label))
            {
                Navigate(page, "CanDoNext", "DoNext");
            }
        }
        if (midAct != null && !midLabel.NullOrEmpty())
        {
            Rect middle = new Rect(rect.x + rect.width / 2f - w / 2f, y, w, h);
            if (FootChip(middle, midLabel))
            {
                midAct();
            }
        }
        if (KeyBindingDefOf.Cancel.KeyDownEvent)
        {
            Navigate(page, "CanDoBack", "DoBack");
        }
        if (KeyBindingDefOf.Accept.KeyDownEvent)
        {
            Navigate(page, "CanDoNext", "DoNext");
        }
    }

    /// <summary>
    /// A foot button that still fires when the page above it has already taken the mouse-down for
    /// itself - the ideo preset page's scroll view does, and its foot then looked dead.
    /// </summary>
    /// <summary>
    /// The xenotype editor, which the page used to draw itself: same dialog and same callback the
    /// page opens, just reached from the theme's foot.
    /// </summary>
    private static void OpenXenotypeEditor(Page page)
    {
        try
        {
            FieldInfo indexField = AccessTools.Field(typeof(Page_ConfigureStartingPawns), "curPawnIndex");
            int index = indexField == null ? 0 : Convert.ToInt32(indexField.GetValue(page));
            Find.WindowStack.Add(new Dialog_CreateXenotype(index, () =>
            {
                CharacterCardUtility.cachedCustomXenotypes = null;
                StartingPawnUtility.RandomizePawn(index);
            }));
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }

    private static bool FootChip(Rect slot, string label)
    {
        return SeriesUi.Chip(slot, label, clickable: false) || SeriesUi.Click(slot);
    }

    private static bool FootPrimary(Rect slot, string label)
    {
        bool hit = SeriesUi.Primary(slot, label, null, true, null);
        return hit || SeriesUi.Click(slot);
    }

    private static void Navigate(Page page, string canName, string doName)
    {
        MethodInfo can = AccessTools.Method(typeof(Page), canName);
        MethodInfo act = AccessTools.Method(typeof(Page), doName);
        if (can == null || act == null)
        {
            return;
        }
        if ((bool)can.Invoke(page, null))
        {
            act.Invoke(page, null);
        }
    }

    public static void Done()
    {
        if (NewColonyScope.On)
        {
            NewColonyScope.On = false;
            Theme.CloseScrolls();
            Theme.Reset();
        }
        Failsafe.Unwatch(Part);
    }

    public static Texture2D IconOf(Type type)
    {
        Texture2D icon;
        if (IconCache.TryGetValue(type, out icon))
        {
            return icon;
        }
        string name;
        if (!PageIcons.TryGetValue(type.FullName ?? type.Name, out name))
        {
            name = "file-text";
        }
        icon = CoreWidgets.Icon(name);
        IconCache[type] = icon;
        return icon;
    }

    public static Texture2D TitleIcon()
    {
        return CoreWidgets.Icon("users-three");
    }
}
