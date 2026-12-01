using System;
using System.Collections.Generic;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The colonists' table: a heading strip that sorts, one row a colonist, and the bottom bar that
/// changes many colonists at once. The columns are the game's own (PawnTableDefOf.Assign), so a mod
/// that adds a column to this table still gets its column here; columns the mod doesn't know are
/// drawn by the game itself, in place.
/// </summary>
[StaticConstructorOnStartup]
internal static class AssignTable
{
    public const float RowHeight = 40f;
    public const float RowGap = 3f;
    public const float HeadHeight = 26f;
    public const float ToolbarHeight = 30f;

    private const float ColGap = 6f;
    private const float NameWidth = 208f;
    private const float IconWidth = 44f;
    private const float PolicyWidth = 176f;
    private const float PolicyMin = 104f;
    private const float PortraitSize = 30f;
    private const float TickSize = 20f;

    private static readonly List<PawnColumnDef> shown = new List<PawnColumnDef>();
    private static readonly List<float> widths = new List<float>();
    private static readonly List<int> flexible = new List<int>();
    private static readonly List<Pawn> who = new List<Pawn>();
    private static readonly HashSet<int> picked = new HashSet<int>();
    private static readonly object PickGroup = new object();

    private static PawnTable table;
    private static Vector2 scroll;
    private static int signature = int.MinValue;

    private static UIRethemedAssignSettings Settings => UIRethemedAssignMod.Settings;

    public static PawnTable Table => table;

    public static int Count
    {
        get
        {
            if (table == null)
            {
                return 0;
            }
            try
            {
                return table.PawnsListForReading.Count;
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }

    public static void Refresh(PawnTable pawnTable)
    {
        table = pawnTable;
    }

    public static void Opened()
    {
        signature = int.MinValue;
    }

    public static void Clear()
    {
        table = null;
        scroll = Vector2.zero;
        signature = int.MinValue;
        picked.Clear();
    }

    public static float NeededHeight(int rows)
    {
        float rowsHeight = rows <= 0 ? 0f : rows * (RowHeight + RowGap) - RowGap;
        float bulk = Settings.bulkEdit ? BulkBar.Height + 4f : 0f;
        return HeadHeight + 2f + rowsHeight + bulk;
    }

    public static void Draw(Rect rect, PawnTable pawnTable)
    {
        table = pawnTable;
        List<PawnColumnDef> columns = table.Columns;
        List<Pawn> pawns = table.PawnsListForReading;
        Sync(pawns);
        Layout(columns, rect.width);
        float bulkHeight = Settings.bulkEdit ? BulkBar.Height + 4f : 0f;
        Rect head = new Rect(rect.x, rect.y, rect.width, HeadHeight);
        Rect list = new Rect(rect.x, head.yMax + 2f, rect.width, rect.height - HeadHeight - 2f - bulkHeight);
        Rect bulk = new Rect(rect.x, rect.yMax - BulkBar.Height, rect.width, BulkBar.Height);
        Head(head, pawnTable);
        if (pawns.Count == 0)
        {
            CoreWidgets.Empty(list, "UIRethemedAssign_Empty".Translate().ToString());
        }
        else
        {
            float content = pawns.Count * (RowHeight + RowGap) - RowGap;
            Rect view = Theme.BeginScroll(list, ref scroll, content);
            try
            {
                for (int i = 0; i < pawns.Count; i++)
                {
                    float y = i * (RowHeight + RowGap);
                    if (y + RowHeight < scroll.y || y > scroll.y + list.height)
                    {
                        continue;
                    }
                    Row(new Rect(view.x, view.y + y, view.width, RowHeight), pawns[i], i, pawnTable);
                }
            }
            finally
            {
                Theme.EndScroll();
            }
        }
        if (Settings.bulkEdit)
        {
            Bulk(bulk, pawns);
        }
    }

    private static void Sync(List<Pawn> pawns)
    {
        int sig = pawns.Count * 397;
        for (int i = 0; i < pawns.Count; i++)
        {
            sig = sig * 31 + pawns[i].thingIDNumber;
        }
        if (sig != signature)
        {
            signature = sig;
            if (table != null)
            {
                table.SetDirty();
            }
            Prune(pawns);
        }
    }

    private static void Prune(List<Pawn> pawns)
    {
        if (picked.Count == 0)
        {
            return;
        }
        HashSet<int> alive = new HashSet<int>();
        for (int i = 0; i < pawns.Count; i++)
        {
            alive.Add(pawns[i].thingIDNumber);
        }
        picked.RemoveWhere(id => !alive.Contains(id));
    }

    private static void Layout(List<PawnColumnDef> columns, float width)
    {
        shown.Clear();
        widths.Clear();
        flexible.Clear();
        for (int i = 0; i < columns.Count; i++)
        {
            PawnColumnDef def = columns[i];
            if (def == null || def.defName == "RemainingSpace")
            {
                continue;
            }
            shown.Add(def);
            if (IsGap(def))
            {
                widths.Add(6f);
                continue;
            }
            float preferred = PreferredWidth(def);
            widths.Add(preferred);
            if (IsPolicy(def))
            {
                flexible.Add(widths.Count - 1);
            }
        }
        if (widths.Count == 0)
        {
            return;
        }
        float used = ColGap * (widths.Count - 1);
        for (int i = 0; i < widths.Count; i++)
        {
            used += widths[i];
        }
        float spare = width - used;
        if (spare > 0f && flexible.Count > 0)
        {
            float share = spare / flexible.Count;
            for (int i = 0; i < flexible.Count; i++)
            {
                int at = flexible[i];
                widths[at] += share;
            }
        }
        else if (spare < 0f)
        {
            float need = -spare;
            if (flexible.Count > 0)
            {
                float canGive = 0f;
                for (int i = 0; i < flexible.Count; i++)
                {
                    canGive += Mathf.Max(0f, widths[flexible[i]] - PolicyMin);
                }
                float take = Mathf.Min(need, canGive);
                if (canGive > 0f && take > 0f)
                {
                    for (int i = 0; i < flexible.Count; i++)
                    {
                        int at = flexible[i];
                        float give = Mathf.Max(0f, widths[at] - PolicyMin) / canGive * take;
                        widths[at] -= give;
                    }
                    need -= take;
                }
            }
            if (need > 0f)
            {
                float total = 0f;
                for (int i = 0; i < widths.Count; i++)
                {
                    total += widths[i];
                }
                if (total > 0f)
                {
                    float scale = Mathf.Max(0.4f, (total - need) / total);
                    for (int i = 0; i < widths.Count; i++)
                    {
                        widths[i] *= scale;
                    }
                }
            }
        }
    }

    private static float PreferredWidth(PawnColumnDef def)
    {
        switch (def.defName)
        {
            case "LabelShortWithIcon":
            case "LabelWithIcon":
            case "Label":
                return NameWidth;
            case "MedicalCare":
            case "HostilityResponse":
            case "Ideo":
            case "Xenotype":
                return IconWidth;
            case "Carry":
                return 92f;
            case "Outfit":
            case "FoodRestriction":
            case "DrugPolicy":
            case "Reading":
                return PolicyWidth;
        }
        if (def.width > 0f)
        {
            return Mathf.Max(40f, def.width);
        }
        return table == null ? 90f : Mathf.Max(40f, def.Worker.GetOptimalWidth(table));
    }

    private static bool IsGap(PawnColumnDef def)
    {
        return def.defName != null && def.defName.StartsWith("Gap", StringComparison.Ordinal);
    }

    private static bool IsName(PawnColumnDef def)
    {
        return def.defName != null && def.defName.StartsWith("Label", StringComparison.Ordinal);
    }

    private static bool IsPolicy(PawnColumnDef def)
    {
        switch (def.defName)
        {
            case "Outfit":
            case "FoodRestriction":
            case "DrugPolicy":
            case "Reading":
                return true;
            default:
                return false;
        }
    }

    private static void Head(Rect strip, PawnTable pawnTable)
    {
        CoreWidgets.HeadingStrip(strip);
        float x = strip.x;
        for (int i = 0; i < shown.Count; i++)
        {
            PawnColumnDef def = shown[i];
            Rect cell = new Rect(x, strip.y, widths[i], strip.height);
            x += widths[i] + ColGap;
            if (IsGap(def))
            {
                continue;
            }
            bool sorted = pawnTable.SortingBy == def;
            bool descending = pawnTable.SortingDescending;
            string label = def.LabelCap.ToString();
            string tip = def.headerTip.NullOrEmpty() ? "UIRethemedAssign_SortTip".Translate().ToString() : def.headerTip;
            Texture icon = IsName(def) || IsPolicy(def) ? null : AssignWidgets.ForColumn(def);
            bool clicked = icon != null
                ? CoreWidgets.SortHeading(cell, null, icon, sorted, descending, label, tip, false)
                : CoreWidgets.SortHeading(cell, label, null, sorted, descending, label, tip, IsName(def));
            if (clicked && def.sortable)
            {
                Cycle(pawnTable, def);
            }
        }
    }

    private static void Cycle(PawnTable pawnTable, PawnColumnDef def)
    {
        if (pawnTable.SortingBy != def)
        {
            pawnTable.SortBy(def, true);
        }
        else if (pawnTable.SortingDescending)
        {
            pawnTable.SortBy(def, false);
        }
        else
        {
            pawnTable.SortBy(null, false);
        }
    }

    private static void Row(Rect row, Pawn pawn, int index, PawnTable pawnTable)
    {
        bool selected = Find.Selector.IsSelected(pawn);
        CoreWidgets.ListRow(row, selected, index % 2 == 1, Theme.HighlightGreen);
        if (Settings.markHovered && Mouse.IsOver(row))
        {
            new LookTargets(pawn).Highlight(true, pawn.IsColonist);
        }
        float x = row.x;
        for (int i = 0; i < shown.Count; i++)
        {
            Rect cell = new Rect(x, row.y, widths[i], row.height);
            x += widths[i] + ColGap;
            PawnColumnDef def = shown[i];
            if (IsGap(def))
            {
                continue;
            }
            if (IsName(def))
            {
                Name(cell, pawn);
            }
            else
            {
                AssignCells.Draw(cell, pawn, def, pawnTable, Targets(pawn));
            }
        }
    }

    private static void Name(Rect cell, Pawn pawn)
    {
        Rect hit = new Rect(cell.x + (Settings.bulkEdit ? TickSize + 8f : 2f), cell.y, cell.width, cell.height);
        float x = hit.x;
        if (Settings.bulkEdit)
        {
            Rect tick = new Rect(cell.x + 2f, Mathf.Round(cell.center.y - TickSize / 2f), TickSize, TickSize);
            bool? set = CoreWidgets.Tick(tick, PickGroup, picked.Contains(pawn.thingIDNumber), Theme.HighlightGreen, true, false, false, -1f,
                "UIRethemedAssign_Pick".Translate().ToString(), "UIRethemedAssign_PickTip".Translate().ToString());
            if (set.HasValue)
            {
                if (set.Value)
                {
                    picked.Add(pawn.thingIDNumber);
                }
                else
                {
                    picked.Remove(pawn.thingIDNumber);
                }
            }
        }
        Rect portrait = new Rect(x, Mathf.Round(cell.center.y - PortraitSize / 2f), PortraitSize, PortraitSize);
        CoreWidgets.Portrait(portrait, pawn, null);
        Rect label = new Rect(portrait.xMax + 8f, cell.y, cell.xMax - portrait.xMax - 10f, cell.height);
        if (label.width > 0f)
        {
            Theme.LabelTruncated(label, pawn.LabelShortCap, TextAnchor.MiddleLeft, Theme.TextBright);
        }
        if (Widgets.ButtonInvisible(hit))
        {
            CameraJumper.TryJumpAndSelect(pawn);
            if (Current.ProgramState == ProgramState.Playing && Event.current.button == 0)
            {
                Find.MainTabsRoot.EscapeCurrentTab(false);
            }
        }
        else if (Mouse.IsOver(hit))
        {
            TipSignal tooltip = pawn.GetTooltip();
            tooltip.text = "ClickToJumpTo".Translate() + "\n\n" + tooltip.text;
            TooltipHandler.TipRegion(hit, tooltip);
        }
    }

    private static List<Pawn> Targets(Pawn pawn)
    {
        who.Clear();
        if (picked.Count > 0 && table != null)
        {
            List<Pawn> pawns = table.PawnsListForReading;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (picked.Contains(pawns[i].thingIDNumber))
                {
                    who.Add(pawns[i]);
                }
            }
        }
        if (who.Count == 0)
        {
            who.Add(pawn);
        }
        return who;
    }

    private static void Bulk(Rect rect, List<Pawn> pawns)
    {
        float right;
        Rect row = BulkBar.Strip(rect, picked.Count > 0, out right);
        string text = picked.Count > 0
            ? "UIRethemedAssign_Picked".Translate(picked.Count).ToString()
            : "UIRethemedAssign_BulkHint".Translate().ToString();
        BulkBar.Who(row, right, text, AssignWidgets.Colonists, picked.Count > 0,
            "UIRethemedAssign_BulkTip".Translate().ToString());
        bool all = pawns.Count > 0 && picked.Count == pawns.Count;
        string label = all
            ? "UIRethemedAssign_UnpickAll".Translate().ToString()
            : "UIRethemedAssign_PickAll".Translate(pawns.Count).ToString();
        if (BulkBar.Action(row, ref right, label, all ? CoreWidgets.CloseTex : CoreWidgets.CheckTex, pawns.Count > 0,
                "UIRethemedAssign_PickAllTip".Translate().ToString(), null, Theme.HighlightGreen))
        {
            if (all)
            {
                picked.Clear();
            }
            else
            {
                picked.Clear();
                for (int i = 0; i < pawns.Count; i++)
                {
                    picked.Add(pawns[i].thingIDNumber);
                }
            }
        }
        if (picked.Count > 0 && BulkBar.Clear(row, ref right, "UIRethemedAssign_Clear".Translate().ToString(),
                "UIRethemedAssign_ClearTip".Translate().ToString()))
        {
            picked.Clear();
        }
    }
}
