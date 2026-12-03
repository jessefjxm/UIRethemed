using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// The character card of the new colony's character page, drawn in the series' own language: a header
/// with the portrait and the pawn's tags, then blocks - background, traits, disabled work - on the
/// left and the skill rows with their bars on the right. The game's card is dense text in one column;
/// this keeps the same information but gives each group its own panel and its own line.
/// </summary>
internal static class CharacterPanel
{
    private const float HeaderHeight = 76f;
    private const float Gap = 8f;

    public static bool Draw(Rect rect, Pawn pawn)
    {
        if (pawn == null || rect.width < 320f || rect.height < 240f)
        {
            return false;
        }
        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        Color oldColor = GUI.color;
        try
        {
            // The card is the page's own black body: only its blocks are lifted to the panel colour,
            // which is what gives the page the black body / grey block / dark title strip order the
            // series uses everywhere else. The portrait that the lifted frame used to cover is no
            // longer drawn (CharacterPage lays this pane out), so the strip above the header is free
            // for the block's own second-level heading.
            SeriesUi.Surface(rect, Theme.BGLight, Color.Lerp(Theme.BGLight, Theme.HighlightGray, 0.45f));
            // The card's own layout, the one the player drew in the layout workbench: header strip on
            // top, backstory and traits in the left column, skills filling the right one. The blocks
            // are placed from the card's edges so the same numbers hold at any window size.
            Rect heading = new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 24f);
            Headings.Secondary(heading, "user", "UIRethemedNewColony_Character".Translate().ToString());
            Header(new Rect(rect.x + 10f, rect.y + 34f, rect.width - 20f, HeaderHeight), pawn);

            const float PadLeft = 10f;
            const float PadRight = 14f;
            const float Bottom = 14f;
            const float Top = 130f;
            float bioW = Mathf.Min(208f, (rect.width - PadLeft - PadRight - Gap) * 0.5f);
            Rect bio = new Rect(rect.x + PadLeft, rect.y + Top, bioW, 200f);
            if (bio.yMax > rect.yMax - Bottom - 84f)
            {
                bio.height = Mathf.Max(84f, rect.yMax - Bottom - 84f - bio.y);
            }
            Rect traitsBlock = new Rect(rect.x + PadLeft, bio.yMax + Gap, bioW - 4f,
                Mathf.Max(84f, rect.yMax - Bottom - bio.yMax - Gap));
            Rect right = new Rect(bio.xMax + Gap, rect.y + Top, rect.xMax - PadRight - bio.xMax - Gap,
                rect.yMax - Bottom - rect.y - Top);
            Block(bio, "Backstory".Translate().ToString(), out Rect bioBody);
            Background(bioBody, pawn);
            Block(traitsBlock, "Traits".Translate().ToString(), out Rect traitBody);
            TraitChips(traitBody, pawn);
            Skills(right, pawn);
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return false;
        }
        finally
        {
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;
        }
    }

    private static int DisabledCount(Pawn pawn)
    {
        try
        {
            return DisabledWork(pawn, 8).Count;
        }
        catch
        {
            return 0;
        }
    }

    private static float TraitBlockHeight(Pawn pawn)
    {
        return 0f;
    }

    /// <summary>Portrait, name and the tags the game shows as loose words, as chips.</summary>
    private static void Header(Rect rect, Pawn pawn)
    {
        Rect portrait = new Rect(rect.x, rect.y, HeaderHeight, HeaderHeight);
        Rounded.Fill(portrait, Theme.BGLight);
        Rounded.Border(portrait, Theme.HighlightGray);
        try
        {
            GUI.DrawTexture(portrait.ContractedBy(4f), PortraitsCache.Get(pawn, new Vector2(HeaderHeight - 8f, HeaderHeight - 8f), Rot4.South));
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        float x = portrait.xMax + 10f;
        Rect name = new Rect(x, rect.y + 4f, rect.width - HeaderHeight - 10f, 36f);
        Theme.LabelTruncated(name, pawn.LabelShortCap, TextAnchor.MiddleLeft, Theme.TextBright, GameFont.Medium);

        float chipY = rect.y + 46f;
        string gender = pawn.gender == Gender.Female ? "Female".Translate().ToString() : "Male".Translate().ToString();
        x = ChipAt(x, chipY, "gender-" + (pawn.gender == Gender.Female ? "female" : "male"), gender);
        x = ChipAt(x, chipY, "calendar-dots", pawn.ageTracker.AgeBiologicalYears.ToString());
        if (ModsConfig.BiotechActive && pawn.genes != null && pawn.genes.Xenotype != null)
        {
            x = ChipAt(x, chipY, "dna", pawn.genes.XenotypeLabelCap);
        }
        // The childhood chip is deliberately not drawn: the header keeps gender / age / xenotype,
        // and the backstory block below carries the title.
    }

    private static float ChipAt(float x, float y, string icon, string label)
    {
        if (label.NullOrEmpty())
        {
            return x;
        }
        float width = Mathf.Min(220f, CoreWidgets.Width(label, GameFont.Small) + 40f);
        Rect rect = new Rect(x, y, width, 26f);
        Rounded.Fill(rect, Theme.BGLight);
        Rounded.Border(rect, Theme.HighlightGray);
        Color old = GUI.color;
        GUI.color = Theme.TextDim;
        GUI.DrawTexture(new Rect(rect.x + 8f, rect.center.y - 8f, 16f, 16f), CoreWidgets.Icon(icon));
        GUI.color = old;
        Theme.LabelTruncated(new Rect(rect.x + 28f, rect.y, rect.width - 34f, rect.height), label,
            TextAnchor.MiddleLeft, Theme.TextSilver);
        return rect.xMax + 6f;
    }

    /// <summary>A titled block; returns the room below its title strip.</summary>
    private static void Block(Rect rect, string title, out Rect body)
    {
        Rect bar;
        body = CoreWidgets.Panel(rect, title, CoreWidgets.Icon("list"), out bar, 0);
        body = new Rect(body.x + 8f, body.y + 6f, body.width - 16f, body.height - 10f);
    }

    private static void Background(Rect rect, Pawn pawn)
    {
        float y = rect.y;
        if (pawn.story?.Childhood != null)
        {
            y = BackgroundRow(rect, y, "baby", "Childhood".Translate().ToString(),
                pawn.story.Childhood.TitleCapFor(pawn.gender), pawn, pawn.story.Childhood);
        }
        if (pawn.story?.Adulthood != null)
        {
            y = BackgroundRow(rect, y, "user", "Adulthood".Translate().ToString(),
                pawn.story.Adulthood.TitleCapFor(pawn.gender), pawn, pawn.story.Adulthood);
        }
        List<string> disabled = DisabledWork(pawn, 4);
        if (disabled.Count > 0)
        {
            float y2 = y + 4f;
            Theme.LabelTruncated(new Rect(rect.x, y2, rect.width, 20f), "IncapableOf".Translate().ToString() + ":",
                TextAnchor.MiddleLeft, Theme.TextDim);
            y2 += 22f;
            float x = rect.x;
            foreach (string label in disabled)
            {
                float width = CoreWidgets.Width(label, GameFont.Small) + 18f;
                if (x + width > rect.xMax)
                {
                    x = rect.x;
                    y2 += 26f;
                }
                Rect chip = new Rect(x, y2, width, 22f);
                Rounded.Fill(chip, new Color(0.42f, 0.16f, 0.16f));
                Rounded.Border(chip, Theme.TextRed);
                Theme.LabelTruncated(chip.ContractedBy(4f), label, TextAnchor.MiddleCenter, Theme.TextBright);
                x += width + 6f;
            }
        }
    }

    private static float BackgroundRow(Rect rect, float y, string icon, string caption, string value, Pawn pawn,
        BackstoryDef backstory)
    {
        Color old = GUI.color;
        GUI.color = Theme.TextDim;
        GUI.DrawTexture(new Rect(rect.x, y + 3f, 16f, 16f), CoreWidgets.Icon(icon));
        GUI.color = old;
        Rect row = new Rect(rect.x, y, rect.width, 24f);
        Theme.LabelTruncated(new Rect(rect.x + 24f, y, rect.width - 24f, 22f), caption + "  " + value,
            TextAnchor.MiddleLeft, Theme.TextSilver);
        // The vanilla card shows the full backstory on hover; the theme's rows keep that, or the
        // block is only a pair of titles (the player's "鼠标悬浮应显示背景故事的详细信息" note).
        if (backstory != null)
        {
            TooltipHandler.TipRegion(row, new TipSignal(() => backstory.FullDescriptionFor(pawn).Resolve(),
                backstory.shortHash * 7919));
        }
        return y + 26f;
    }

    /// <summary>How tall the trait chips will be when wrapped at this width.</summary>
    private static float TraitChipsHeight(Pawn pawn, float width)
    {
        if (pawn?.story?.traits == null)
        {
            return 0f;
        }
        float total = 0f;
        foreach (Trait trait in pawn.story.traits.allTraits)
        {
            total += CoreWidgets.Width(trait.LabelCap, GameFont.Small) + 26f;
        }
        int rows = Mathf.Max(1, Mathf.CeilToInt(total / Mathf.Max(1f, width)));
        return rows * 28f + 4f;
    }

    private static void TraitChips(Rect rect, Pawn pawn)
    {
        float x = rect.x;
        float y = rect.y;
        foreach (Trait trait in pawn.story.traits.allTraits)
        {
            string label = trait.LabelCap;
            float width = CoreWidgets.Width(label, GameFont.Small) + 20f;
            if (x + width > rect.xMax)
            {
                x = rect.x;
                y += 28f;
            }
            if (y + 24f > rect.yMax)
            {
                return;
            }
            Rect chip = new Rect(x, y, width, 24f);
            Color tint = trait.def.conflictingTraits.Count > 0 ? Theme.TextRed : Theme.TextYellow;
            Rounded.Fill(chip, Color.Lerp(Theme.BGLight, tint, 0.18f));
            Rounded.Border(chip, tint);
            Theme.LabelTruncated(chip.ContractedBy(6f), label, TextAnchor.MiddleCenter, Theme.TextBright);
            if (Mouse.IsOver(chip))
            {
                Trait hovered = trait;
                TooltipHandler.TipRegion(chip, new TipSignal(
                    () => hovered.LabelCap.Colorize(ColoredText.TipSectionTitleColor) + "\n\n" +
                          hovered.TipString(pawn),
                    trait.def.shortHash * 7919));
            }
            x += width + 6f;
        }
    }

    private static void Skills(Rect rect, Pawn pawn)
    {
        Rect bar;
        Rect body = CoreWidgets.Panel(rect, "Skills".Translate().ToString(), CoreWidgets.Icon("chart-bar"), out bar, 0);
        body = new Rect(body.x + 8f, body.y + 6f, body.width - 16f, body.height - 12f);
        List<SkillRecord> skills = pawn.skills?.skills;
        if (skills.NullOrEmpty())
        {
            return;
        }
        float rowHeight = Mathf.Clamp(Mathf.Floor((body.height - 4f) / skills.Count), 22f, 32f);
        float y = body.y;
        for (int i = 0; i < skills.Count; i++)
        {
            SkillRecord record = skills[i];
            if (y + rowHeight > body.yMax)
            {
                break;
            }
            Rect row = new Rect(body.x, y, body.width, rowHeight);
            if (i % 2 == 1)
            {
                Rounded.Fill(row, Color.Lerp(Theme.BGLight, Color.white, 0.03f));
            }
            float value = record.TotallyDisabled ? 0f : record.Level / 20f;
            string valueText = record.TotallyDisabled ? "—" : record.Level.ToString();
            Texture icon = CoreWidgets.Icon(IconFor(record.def));
            CoreWidgets.BarRow(new Rect(row.x + 6f, row.y, row.width - 12f, row.height), icon,
                record.TotallyDisabled ? Theme.TextFaint : Theme.TextGreen, record.def.LabelCap,
                Mathf.Min(96f, row.width * 0.3f), valueText, 30f, value, 8f);
            Theme.Divider(row.x + 6f, row.yMax - 1f, row.width - 12f);
            y += rowHeight;
        }
    }

    internal static string IconName(SkillDef skill) => IconFor(skill);

    private static string IconFor(SkillDef skill)
    {
        switch (skill.defName)
        {
            case "Shooting": return "crosshair";
            case "Melee": return "sword";
            case "Construction": return "hammer";
            case "Mining": return "shovel";
            case "Cooking": return "cooking-pot";
            case "Plants": return "plant";
            case "Animals": return "paw-print";
            case "Crafting": return "wrench";
            case "Artistic": return "paint-brush";
            case "Medicine": return "first-aid";
            case "Social": return "chats";
            case "Intellectual": return "flask";
            default: return "star";
        }
    }

    private static List<string> DisabledWork(Pawn pawn, int max)
    {
        var list = new List<string>();
        try
        {
            foreach (WorkTypeDef work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
            {
                if (list.Count >= max)
                {
                    break;
                }
                if (pawn.WorkTypeIsDisabled(work))
                {
                    list.Add(work.gerundLabel.CapitalizeFirst());
                }
            }
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        return list;
    }
}

/// <summary>
/// The team skill summary under the card: the game draws a small skill widget per cell, which reads
/// as unlabelled glyphs at this size. The theme lists the same numbers - icon, name, value - in the
/// page's own language instead.
/// </summary>
internal static class TeamSkillPanel
{
    /// <summary>Top of the panel as last drawn, so the card above can grow into the freed room.</summary>
    public static float LastTop;

    /// <summary>The panel's own height, so the card above knows where the panel's top will be.</summary>
    public static float LastHeight;

    /// <summary>Bottom of the card as last drawn, so the panel below never runs under it.</summary>
    public static float LastBottom;

    /// <summary>
    /// The exact rect the page worked out for the panel this frame (the player's layout); when it is
    /// set the panel is drawn there and the old corner-fitting calculation is skipped.
    /// </summary>
    public static Rect? NextRect;

    /// <summary>The pawn the page has selected; its own share of each skill is the green part.</summary>
    private static Pawn Selected()
    {
        try
        {
            List<Pawn> pawns = Find.GameInitData?.startingAndOptionalPawns;
            object index = AccessTools.Field(typeof(Page_ConfigureStartingPawns), "curPawnIndex")
                ?.GetValue(Find.WindowStack?.WindowOfType<Page_ConfigureStartingPawns>());
            if (pawns == null || index == null)
            {
                return null;
            }
            int i = Convert.ToInt32(index);
            return i >= 0 && i < pawns.Count ? pawns[i] : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool Draw(Rect rect)
    {
        try
        {
            List<SkillDef> skills = DefDatabase<SkillDef>.AllDefsListForReading.FindAll(sd => sd.pawnCreatorSummaryVisible);
            if (skills.Count == 0)
            {
                return true;
            }
            const int columns = 4;
            const float cellHeight = 22f;
            int rows = Mathf.CeilToInt(skills.Count / (float)columns);
            // The panel hugs its content and sits in the corner: 10 px from the window's bottom and
            // right, the same on both. It used to fill whatever the page handed it, which left a band
            // of empty panel under the grid and a different gap on the right.
            Rect window = NewColonyTab.LastWindow;
            float height = 6f + 24f + 4f + rows * cellHeight + 6f;
            Rect panel;
            if (NextRect.HasValue)
            {
                // The player's layout: the page computes this rect from the window's grid.
                panel = NextRect.Value;
                NextRect = null;
                height = panel.height;
            }
            else if (window.width > 200f)
            {
                // The page's own summary rect is the old full-width strip; the grid puts the panel
                // under the card instead, so the summary lines up with the card's left edge.
                float cardX = 16f + 134f + 12f;
                panel = new Rect(cardX, window.height - SeriesUi.FooterBarHeight - 14f - 104f,
                    window.width - 16f - cardX, 104f);
                height = panel.height;
            }
            else
            {
                panel = new Rect(rect.x + 17f, rect.yMax - height, rect.width - 34f, height);
            }
            LastTop = panel.y;
            LastHeight = height;
            // The card above grows down to LastTop, but that value is one frame old; when the page's
            // own layout moved the panel down in between, the two overlapped. This is the other half
            // of the same agreement: the panel never starts above the card's bottom.
            float floor = TeamSkillPanel.LastBottom + 10f;
            if (panel.y < floor && panel.yMax - floor >= 70f)
            {
                panel.y = floor;
            }
            Rounded.Fill(panel, Theme.BGLight);
            Rounded.Border(panel, SeriesUi.PanelEdge);
            Rect head = new Rect(panel.x + 6f, panel.y + 6f, panel.width - 12f, 24f);
            Headings.Secondary(head, "users-three", "UIRethemedNewColony_TeamSkillTotal".Translate().ToString());
            float gridY = head.yMax + 4f;
            float spare = panel.yMax - 8f - (gridY + rows * cellHeight);
            if (spare > 4f)
            {
                gridY += Mathf.Min(spare, 10f);
            }
            Rect grid = new Rect(panel.x + 10f, gridY, panel.width - 20f, rows * cellHeight);
            float cellWidth = grid.width / columns;
            Pawn selected = Selected();
            List<Pawn> pawns = Find.GameInitData?.startingAndOptionalPawns;
            int[] totals = new int[skills.Count];
            int[] own = new int[skills.Count];
            int largest = 1;
            for (int i = 0; i < skills.Count; i++)
            {
                if (pawns != null)
                {
                    foreach (Pawn pawn in pawns)
                    {
                        if (pawn?.skills != null)
                        {
                            totals[i] += pawn.skills.GetSkill(skills[i]).Level;
                        }
                    }
                }
                own[i] = selected?.skills?.GetSkill(skills[i])?.Level ?? 0;
                largest = Mathf.Max(largest, totals[i]);
            }
            for (int i = 0; i < skills.Count; i++)
            {
                Rect cell = new Rect(grid.x + (i / rows) * cellWidth, grid.y + (i % rows) * cellHeight,
                    cellWidth - 6f, cellHeight - 2f);
                Row(cell, skills[i], totals[i], own[i], largest);
            }
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return false;
        }
    }

    /// <summary>
    /// One skill: the team's whole total in blue, the selected pawn's share of it in green, so the
    /// bar reads as "this is what the others add up to as well".
    /// </summary>
    private static void Row(Rect cell, SkillDef skill, int total, int own, int scale)
    {
        float iconWidth = 20f;
        Texture2D icon = CoreWidgets.Icon(CharacterPanel.IconName(skill));
        if (icon != null)
        {
            GUI.color = Theme.TextGreen;
            GUI.DrawTexture(new Rect(cell.x, cell.y + (cell.height - 18f) / 2f, 18f, 18f), icon);
            GUI.color = Color.white;
        }
        float valueWidth = 26f;
        float labelWidth = Mathf.Min(cell.width * 0.42f, CoreWidgets.Width(skill.LabelCap, GameFont.Small) + 2f);
        Rect label = new Rect(cell.x + iconWidth, cell.y, labelWidth, cell.height);
        Theme.LabelTruncated(label, skill.LabelCap, TextAnchor.MiddleLeft, Theme.TextBright);
        float barX = label.xMax + 4f;
        float barWidth = Mathf.Max(20f, cell.xMax - valueWidth - barX);
        Rect bar = new Rect(barX, cell.y + (cell.height - 8f) / 2f, barWidth, 8f);
        // The empty part of the bar is the skill cap: a dark track on the panel grey, the same
        // reading the card's skill rows have. It was a 25% grey wash, which sat so close to the
        // panel that the track had visibly disappeared.
        Rounded.Fill(bar, Theme.BG);
        Rounded.Border(bar, Color.Lerp(Theme.BG, Theme.HighlightGray, 0.35f));
        // Against the team's best skill, not a fixed 20: every total is above 20 in a party, so a
        // fixed scale drew every bar full and the blue said nothing.
        float whole = Mathf.Clamp01(total / (float)scale);
        if (whole > 0f)
        {
            Rounded.Fill(new Rect(bar.x, bar.y, bar.width * whole, bar.height),
                Color.Lerp(Theme.BG, new Color(0.36f, 0.56f, 0.92f), 0.85f));
        }
        float share = Mathf.Clamp01(own / (float)scale);
        if (share > 0f)
        {
            Rounded.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Min(share, whole), bar.height),
                Theme.HighlightGreen);
        }
        Theme.LabelTruncated(new Rect(cell.xMax - valueWidth, cell.y, valueWidth, cell.height), total.ToString(),
            TextAnchor.MiddleRight, Theme.TextBright);
    }

    private static Pawn BestOwner(SkillDef skill)
    {
        Pawn best = null;
        int bestLevel = -1;
        List<Pawn> pawns = Find.GameInitData?.startingAndOptionalPawns;
        if (pawns == null)
        {
            return null;
        }
        foreach (Pawn pawn in pawns)
        {
            if (pawn?.skills == null)
            {
                continue;
            }
            int level = pawn.skills.GetSkill(skill).Level;
            if (level > bestLevel)
            {
                bestLevel = level;
                best = pawn;
            }
        }
        return best;
    }
}

/// <summary>
/// The page's right pane: the character card and, beside it, health, relations and possessions as
/// their own blocks with second-level headings.
///
/// The game draws that pane itself (portrait, card, then three columns laid out from a point 100 px
/// below the top, to clear the portrait) which left a hand's height of nothing above "Health" and no
/// heading at all. Taking the pane over is what lets the three blocks start at the card's own top.
/// </summary>
internal static class CharacterPage
{
    private const float Gutter = 12f;
    private const float Head = 28f;

    public static bool Draw(Rect pane, int pawnIndex, bool renderClothes, bool renderHeadgear)
    {
        List<Pawn> pawns = Find.GameInitData?.startingAndOptionalPawns;
        if (pawns == null || pawnIndex < 0 || pawnIndex >= pawns.Count)
        {
            return false;
        }
        Pawn pawn = pawns[pawnIndex];
        if (pawn == null)
        {
            return false;
        }
        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        Color oldColor = GUI.color;
        try
        {
            // The page grid the player laid out: list column, card, health/relations, then the team
            // summary across the card and the right column, ten-odd pixels above the foot band.
            Rect win = NewColonyTab.LastWindow;
            float w = win.width > 200f ? win.width : pane.width + 140f;
            float h = win.height > 200f ? win.height : pane.height + 127f;
            const float Inset = 16f;
            const float Top = 52f;
            const float ListWidth = 134f;
            const float CardWidth = 462f;
            const float TeamHeight = 104f;
            float cardX = Inset + ListWidth + Gutter;
            float rightX = cardX + CardWidth + Gutter;
            // The window rect includes its 6 px frame, and the page's content is drawn inside it:
            // measuring the right margin from the rect left the health block four pixels off the
            // frame instead of sixteen.
            float rightW = w - (Inset + 6f) - rightX;
            float teamBottom = h - SeriesUi.FooterBarHeight - 14f;
            float cardBottom = teamBottom - TeamHeight - Gutter;
            if (rightW < 180f || cardBottom - Top < 260f)
            {
                return false;
            }
            Rect card = new Rect(cardX, Top, CardWidth, cardBottom - Top);
            Rect health = new Rect(rightX, Top, rightW, Mathf.Min(300f, (cardBottom - Top) * 0.62f));
            Rect relations = new Rect(rightX, health.yMax + Gutter, rightW, cardBottom - health.yMax - Gutter);
            if (!CharacterPanel.Draw(card, pawn))
            {
                return false;
            }
            RightColumn(health, relations, pawn);
            TeamSkillPanel.LastBottom = cardBottom;
            TeamSkillPanel.LastTop = teamBottom - TeamHeight;
            TeamSkillPanel.NextRect = new Rect(cardX, cardBottom + Gutter, w - Inset - cardX, TeamHeight);
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            return false;
        }
        finally
        {
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;
        }
    }

    private static void RightColumn(Rect healthRect, Rect relationRect, Pawn pawn)
    {
        List<ThingDefCount> possessions = null;
        try
        {
            Find.GameInitData?.startingPossessions?.TryGetValue(pawn, out possessions);
        }
        catch
        {
            possessions = null;
        }
        bool relations = SocialCardUtility.AnyRelations(pawn);
        bool hasThings = possessions != null && possessions.Count > 0;
        const float gap = 8f;

        Rect health = healthRect;
        Rect healthBody = Block(health, "first-aid", "Health".Translate().ToString());

        Rect relationBlock = default(Rect);
        Rect thingsBlock = default(Rect);
        if (hasThings)
        {
            float half = (relationRect.height - gap) * 0.62f;
            relationBlock = new Rect(relationRect.x, relationRect.y, relationRect.width, half);
            thingsBlock = new Rect(relationRect.x, relationBlock.yMax + gap, relationRect.width,
                relationRect.yMax - relationBlock.yMax - gap);
        }
        else
        {
            relationBlock = relationRect;
        }
        // The bodies are worked out before anything is drawn so one block never paints over another.
        Rect relationBody = Block(relationBlock, "chats", "Relations".Translate().ToString());
        Rect thingsBody = hasThings ? Block(thingsBlock, "archive", "Possessions".Translate().ToString()) : default(Rect);

        HealthCardUtility.DrawHediffListing(healthBody, pawn, showBloodLoss: true);
        if (relations)
        {
            SocialCardUtility.DrawRelationsAndOpinions(relationBody, pawn);
        }
        else
        {
            // Keep the block's frame even when there is nobody to list: dropping it left a black
            // hole the height of the relations card under Health (the player's layout expects a
            // second block there).
            Theme.LabelTruncated(relationBody, "UIRethemedNewColony_NoRelations".Translate().ToString(),
                TextAnchor.MiddleCenter, Theme.TextDim);
        }
        if (hasThings)
        {
            Things(thingsBody, possessions);
        }
    }

    /// <summary>
    /// A block: the same surface and the same second-level heading the character card uses at its
    /// top (Headings.Secondary, not CoreWidgets.Panel's strip), so health and relations read as
    /// siblings of the card instead of two more styles on the page. The game's own centred
    /// "Health / Relations" labels are swallowed by the label patch, or they would paint a second
    /// title over this one.
    /// </summary>
    private static Rect Block(Rect rect, string icon, string title)
    {
        SeriesUi.Surface(rect, Theme.BGLight, SeriesUi.PanelEdge);
        Rect heading = new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 24f);
        Headings.Secondary(heading, icon, title);
        float bodyTop = heading.yMax + 8f;
        return new Rect(rect.x + 10f, bodyTop, rect.width - 20f,
            Mathf.Max(0f, rect.yMax - 14f - bodyTop));
    }

    private static void Things(Rect rect, List<ThingDefCount> items)
    {
        float y = rect.y;
        foreach (ThingDefCount item in items)
        {
            if (y + 26f > rect.yMax)
            {
                return;
            }
            Rect row = new Rect(rect.x, y, rect.width, 26f);
            try
            {
                Widgets.DefIcon(new Rect(row.x, row.y + 3f, 20f, 20f), item.ThingDef);
            }
            catch (Exception ex)
            {
                Failsafe.Caught(ex);
            }
            Theme.LabelTruncated(new Rect(row.x + 26f, row.y, row.width - 26f, row.height),
                item.LabelCap, TextAnchor.MiddleLeft, Theme.TextSilver);
            y += 26f;
        }
    }
}
