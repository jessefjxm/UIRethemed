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
            Header(new Rect(rect.x, rect.y, rect.width, HeaderHeight), pawn);
            float top = rect.y + HeaderHeight + Gap;
            float height = rect.yMax - top;
            float leftWidth = Mathf.Round(rect.width * 0.42f);
            Rect left = new Rect(rect.x, top, leftWidth, height);
            Rect right = new Rect(left.xMax + Gap, top, rect.width - leftWidth - Gap, height);

            Block(left, "Backstory".Translate().ToString(), out Rect leftBody);
            Background(leftBody, pawn);
            float used = leftBody.height - TraitBlockHeight(pawn) - Gap * 2f;
            left.y += leftBody.height + Gap;
            if (pawn.story != null && pawn.story.traits.allTraits.Count > 0 && left.y + Gap < rect.yMax)
            {
                Rect traits = new Rect(left.x, left.y, left.width, Mathf.Min(left.height, rect.yMax - left.y));
                Block(traits, "Traits".Translate().ToString(), out Rect traitBody);
                TraitChips(traitBody, pawn);
            }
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
        Rect name = new Rect(x, rect.y + 2f, rect.width - HeaderHeight - 10f, 36f);
        Theme.LabelTruncated(name, pawn.LabelShortCap, TextAnchor.MiddleLeft, Theme.TextBright, GameFont.Medium);

        float chipY = rect.y + 42f;
        string gender = pawn.gender == Gender.Female ? "Female".Translate().ToString() : "Male".Translate().ToString();
        x = ChipAt(x, chipY, "gender-" + (pawn.gender == Gender.Female ? "female" : "male"), gender);
        x = ChipAt(x, chipY, "calendar-dots", pawn.ageTracker.AgeBiologicalYears.ToString());
        if (ModsConfig.BiotechActive && pawn.genes != null && pawn.genes.Xenotype != null)
        {
            x = ChipAt(x, chipY, "dna", pawn.genes.XenotypeLabelCap);
        }
        if (pawn.story != null && pawn.story.Childhood != null)
        {
            ChipAt(x, chipY, "book-open", pawn.story.Childhood.TitleCapFor(pawn.gender));
        }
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
        SeriesUi.Panel(rect, 6f);
        Rect bar;
        body = CoreWidgets.Panel(rect, title, CoreWidgets.Icon("list"), out bar, 0);
        body = new Rect(body.x + 8f, body.y + 6f, body.width - 16f, body.height - 10f);
    }

    private static void Background(Rect rect, Pawn pawn)
    {
        float y = rect.y;
        if (pawn.story?.Childhood != null)
        {
            y = BackgroundRow(rect, y, "baby", "Childhood".Translate().ToString(), pawn.story.Childhood.TitleCapFor(pawn.gender));
        }
        if (pawn.story?.Adulthood != null)
        {
            y = BackgroundRow(rect, y, "user", "Adulthood".Translate().ToString(), pawn.story.Adulthood.TitleCapFor(pawn.gender));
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

    private static float BackgroundRow(Rect rect, float y, string icon, string caption, string value)
    {
        Color old = GUI.color;
        GUI.color = Theme.TextDim;
        GUI.DrawTexture(new Rect(rect.x, y + 3f, 16f, 16f), CoreWidgets.Icon(icon));
        GUI.color = old;
        Theme.LabelTruncated(new Rect(rect.x + 24f, y, rect.width - 24f, 22f), caption + "  " + value,
            TextAnchor.MiddleLeft, Theme.TextSilver);
        return y + 26f;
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
