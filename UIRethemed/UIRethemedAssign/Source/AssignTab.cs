using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The Assign tab's window: Core's window and title bar, then the table. The game keeps owning the
/// window and its table (so other mods' columns still work); this only draws over it.
/// </summary>
internal static class AssignTab
{
    public const string Part = "Assign tab";

    private const float BaseWidth = 1460f;
    private const float MinHeight = 420f;
    private const float FitHeight = 236f;
    private const float MaxHeight = 900f;
    private const float HeightOfScreen = 0.8f;
    private const float TitleHeight = 40f;
    private const float Pad = 6f;

    private static readonly FieldInfo TableField = AccessTools.Field(typeof(MainTabWindow_PawnTable), "table");

    private static readonly bool Ready = TableField != null;

    private static readonly Action CloseTab = () => Failsafe.Later(() => Find.MainTabsRoot.EscapeCurrentTab(true));

    private static readonly Action OpenSettings = () => Failsafe.Later(() =>
    {
        Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedAssignMod.Instance));
    });

    private static readonly List<SummaryStat> stats = new List<SummaryStat>();

    private static float openedAt;
    private static string otherMods;
    private static bool otherModsRead;

    private static UIRethemedAssignSettings Settings => UIRethemedAssignMod.Settings;

    public static bool On => Settings != null && Settings.assignTab && Ready && !Failsafe.Failed(Part);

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

    private static string TitleText
    {
        get
        {
            MainButtonDef def = DefDatabase<MainButtonDef>.GetNamedSilentFail("Assign");
            if (def != null)
            {
                return def.LabelCap.ToString();
            }
            return "UIRethemedAssign_Title".Translate().ToString();
        }
    }

    public static string OtherMods
    {
        get
        {
            if (!otherModsRead)
            {
                otherModsRead = true;
                List<MethodBase> watched = new List<MethodBase>();
                Add(watched, typeof(MainTabWindow_PawnTable), "DoWindowContents");
                Add(watched, typeof(PawnColumnWorker_Outfit), "DoCell");
                Add(watched, typeof(PawnColumnWorker_FoodRestriction), "DoCell");
                Add(watched, typeof(PawnColumnWorker_DrugPolicy), "DoCell");
                Add(watched, typeof(PawnColumnWorker_Reading), "DoCell");
                Add(watched, typeof(PawnColumnWorker_MedicalCare), "DoCell");
                Add(watched, typeof(PawnColumnWorker_HostilityResponse), "DoCell");
                Add(watched, typeof(PawnColumnWorker_Carry), "DoCell");
                otherMods = PatchReport.OtherMods(watched, new[] { UIRethemedAssignMod.HarmonyId }, new[] { "LazyFridayStudio.UIRethemed." });
            }
            return otherMods;
        }
    }

    private static void Add(List<MethodBase> watched, Type type, string name)
    {
        MethodBase method = AccessTools.Method(type, name);
        if (method != null)
        {
            watched.Add(method);
        }
    }

    private static PawnTable TableOf(MainTabWindow_PawnTable window)
    {
        if (TableField == null || window == null)
        {
            return null;
        }
        try
        {
            return TableField.GetValue(window) as PawnTable;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool Themed(Window window)
    {
        return On && window != null && window.GetType() == typeof(MainTabWindow_AssignThemed);
    }

    public static void Opened()
    {
        openedAt = ThemeMotion.Now;
        AssignTable.Opened();
    }

    public static Vector2 SizeFor(MainTabWindow_PawnTable window)
    {
        float width = Mathf.Min(BaseWidth, UI.screenWidth);
        Vector2 size = Settings.size.Size(new Vector2(width, Mathf.Clamp(UI.screenHeight * HeightOfScreen, MinHeight, MaxHeight)));
        if (Settings.fitToColonists && !Settings.size.fitHeight)
        {
            PawnTable table = TableOf(window);
            int rows = table != null ? table.PawnsListForReading.Count : 0;
            float needed = AssignTable.NeededHeight(rows) + TitleHeight + 6f + Pad * 2f + 6f;
            if (Settings.manageButtons)
            {
                needed += AssignTable.ToolbarHeight + 6f;
            }
            size.y = Mathf.Min(size.y, Mathf.Max(FitHeight, needed));
        }
        return size;
    }

    public static void WarnAboutOtherMods()
    {
        Type type = DefDatabase<MainButtonDef>.GetNamedSilentFail("Assign")?.tabWindowClass;
        if (type != null && type != typeof(MainTabWindow_AssignThemed) && type != typeof(MainTabWindow_Assign))
        {
            Log.Warning("[UI Rethemed - Assign] " + (PatchReport.ModOf(type.Assembly) ?? type.Assembly.GetName().Name) +
                        " swaps the Assign tab for its own window (" + type.FullName +
                        "). The theme only draws over the game's window, so that mod's window is shown as it is.");
        }
        if (OtherMods != null)
        {
            PatchReport.Warn("UI Rethemed - Assign", "the game's Assign tab", OtherMods);
        }
    }

    public static bool Draw(MainTabWindow_PawnTable window, Rect inRect)
    {
        Failsafe.Watch();
        try
        {
            AssignTable.Refresh(TableOf(window));
            DrawWindow(inRect);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
        return Failsafe.Unwatch(Part);
    }

    private static void DrawWindow(Rect inRect)
    {
        Rounded.WindowBackground(inRect, Corners.TopRight);
        Rect inner = GenUI.ContractedBy(inRect, Pad);
        Rect bar = new Rect(inner.x, inner.y, inner.width, TitleHeight);
        Rect room = CoreWidgets.TitleBar(bar, AssignWidgets.Title, TitleText, Age, CloseTab, OpenSettings,
            "UIRethemedAssign_OpenSettingsTip".Translate().ToString(), 0f);
        DrawSummary(room);
        float y = bar.yMax + 6f;
        if (Settings.manageButtons)
        {
            Rect toolbar = new Rect(inner.x, y, inner.width, AssignTable.ToolbarHeight);
            DrawToolbar(toolbar);
            y = toolbar.yMax + 6f;
        }
        Rect body = new Rect(inner.x, y, inner.width, inner.yMax - y);
        PawnTable table = AssignTable.Table;
        if (table == null)
        {
            CoreWidgets.Empty(body, "UIRethemedAssign_Loading".Translate().ToString());
            return;
        }
        AssignTable.Draw(body, table);
    }

    private static void DrawSummary(Rect room)
    {
        int count = AssignTable.Count;
        stats.Clear();
        stats.Add(new SummaryStat(AssignWidgets.Colonists,
            count > 0 ? "UIRethemedAssign_Count".Translate(count).ToString() : "UIRethemedAssign_None".Translate().ToString(),
            Theme.HighlightBlue, count > 0,
            "UIRethemedAssign_Colonists".Translate().ToString(),
            "UIRethemedAssign_ColonistsTip".Translate().ToString()));
        // 24 px is the header buttons' own height (Core's HeaderButtons draws the gear and the close
        // button 24x24, centred on the title bar). Handing the strip the full 40 px bar height made
        // its pill read as a taller control than the two buttons beside it (user report, 2026-12-03).
        Rect strip = new Rect(room.x, Mathf.Round(room.center.y - 12f), room.width, 24f);
        CoreWidgets.SummaryStrip(strip, stats);
    }

    private static void DrawToolbar(Rect rect)
    {
        float x = rect.x;
        x = Manage(rect, x, "ManageApparelPolicies", AssignWidgets.Apparel, Theme.HighlightGreen,
            () => Find.WindowStack.Add(new Dialog_ManageApparelPolicies(null)));
        x = Manage(rect, x, "ManageFoodPolicies", AssignWidgets.Food, Theme.HighlightYellow,
            () => Find.WindowStack.Add(new Dialog_ManageFoodPolicies(null)));
        x = Manage(rect, x, "ManageDrugPolicies", AssignWidgets.Drugs, Theme.HighlightBlue,
            () => Find.WindowStack.Add(new Dialog_ManageDrugPolicies(null)));
        if (ModsConfig.IdeologyActive)
        {
            x = Manage(rect, x, "ManageReadingPolicies", AssignWidgets.Reading, Theme.HighlightGray,
                () => Find.WindowStack.Add(new Dialog_ManageReadingPolicies(null)));
        }
        Rect hint = new Rect(x, rect.y, rect.xMax - x, rect.height);
        if (hint.width > 120f)
        {
            Theme.LabelTruncated(hint, "UIRethemedAssign_Hint".Translate().ToString(), TextAnchor.MiddleRight, Theme.TextFaint);
            CoreWidgets.Tip(hint, "UIRethemedAssign_Hint".Translate().ToString(), "UIRethemedAssign_HintTip".Translate().ToString());
        }
    }

    private static float Manage(Rect toolbar, float x, string key, Texture icon, Color accent, Action act)
    {
        string label = key.Translate().ToString();
        float width = CoreWidgets.ButtonWidth(label, true);
        Rect rect = new Rect(x, toolbar.y, width, toolbar.height);
        if (CoreWidgets.Button(rect, label, icon, accent, true, null))
        {
            act();
        }
        return rect.xMax + 6f;
    }
}
