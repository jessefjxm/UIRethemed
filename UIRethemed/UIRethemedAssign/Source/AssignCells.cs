using System;
using System.Collections.Generic;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// One cell of the table: the well a policy sits in, the icon columns, and the card menu a click
/// opens. Every menu is Core's own choice card (the one the area picker uses), so it says how many
/// colonists already have each policy and lights the ones they all have.
/// </summary>
internal static class AssignCells
{
    private const float FacePadY = 5f;
    private const float CaretWidth = 12f;
    private const float IconSize = 26f;

    public static void Draw(Rect cell, Pawn pawn, PawnColumnDef def, PawnTable table, List<Pawn> targets)
    {
        switch (def.defName)
        {
            case "Outfit":
                ApparelCell(cell, pawn, targets);
                return;
            case "FoodRestriction":
                FoodCell(cell, pawn, targets);
                return;
            case "DrugPolicy":
                DrugCell(cell, pawn, targets);
                return;
            case "Reading":
                ReadingCell(cell, pawn, targets);
                return;
            case "MedicalCare":
                CareCell(cell, pawn, targets);
                return;
            case "HostilityResponse":
                HostilityCell(cell, pawn, targets);
                return;
            case "Ideo":
                IdeoCell(cell, pawn);
                return;
            case "Xenotype":
                XenotypeCell(cell, pawn);
                return;
            case "Carry":
                CarryCell(cell, pawn, targets);
                return;
            default:
                UnknownCell(cell, pawn, def, table);
                return;
        }
    }

    // ---------------------------------------------------------------- apparel

    private static void ApparelCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.outfits == null)
        {
            return;
        }
        if (pawn.IsQuestLodger())
        {
            PolicyFace(cell, "Unchangeable".Translate().ToString(), false, Theme.HighlightGray, null,
                "QuestRelated_Outfit".Translate().ToString());
            return;
        }
        bool forced = pawn.outfits.forcedHandler.SomethingIsForced;
        string label = pawn.outfits.CurrentApparelPolicy != null ? pawn.outfits.CurrentApparelPolicy.label : "";
        PolicyFace(cell, label, forced, Theme.HighlightGreen, () => MenuApparel(targets), forced ? ForcedTip(pawn) : null);
    }

    private static string ForcedTip(Pawn pawn)
    {
        string text = "ForcedApparel".Translate() + ":\n";
        List<Apparel> forced = pawn.outfits.forcedHandler.ForcedApparel;
        for (int i = 0; i < forced.Count; i++)
        {
            text = text + "\n   " + forced[i].LabelCap;
        }
        return text;
    }

    private static void MenuApparel(List<Pawn> targets)
    {
        List<ChoiceItem> extras = new List<ChoiceItem>();
        bool forced = false;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].outfits != null && targets[i].outfits.forcedHandler.SomethingIsForced)
            {
                forced = true;
                break;
            }
        }
        if (forced)
        {
            List<Pawn> who = new List<Pawn>(targets);
            extras.Add(new ChoiceItem
            {
                label = "ClearForcedApparel".Translate().ToString(),
                icon = CoreWidgets.ResetTex,
                accent = Theme.HighlightRed,
                always = true,
                action = () =>
                {
                    for (int i = 0; i < who.Count; i++)
                    {
                        who[i].outfits?.forcedHandler.Reset();
                    }
                }
            });
        }
        OpenPicker(ColumnLabel("Outfit"), AssignWidgets.Apparel,
            Current.Game.outfitDatabase.AllOutfits,
            p => p.label,
            p => p.outfits != null ? p.outfits.CurrentApparelPolicy : null,
            (p, v) => p.outfits.CurrentApparelPolicy = v,
            () => Find.WindowStack.Add(new Dialog_ManageApparelPolicies(null)),
            extras, targets, Theme.HighlightGreen, null, false, null);
    }

    // ---------------------------------------------------------------- food

    private static void FoodCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.foodRestriction == null)
        {
            return;
        }
        string label = pawn.foodRestriction.CurrentFoodPolicy != null ? pawn.foodRestriction.CurrentFoodPolicy.label : "";
        PolicyFace(cell, label, false, Theme.HighlightYellow, () => MenuFood(targets), null);
    }

    private static void MenuFood(List<Pawn> targets)
    {
        OpenPicker(ColumnLabel("FoodRestriction"), AssignWidgets.Food,
            Current.Game.foodRestrictionDatabase.AllFoodRestrictions,
            p => p.label,
            p => p.foodRestriction != null ? p.foodRestriction.CurrentFoodPolicy : null,
            (p, v) => p.foodRestriction.CurrentFoodPolicy = v,
            () => Find.WindowStack.Add(new Dialog_ManageFoodPolicies(null)),
            null, targets, Theme.HighlightYellow, null, false, null);
    }

    // ---------------------------------------------------------------- drugs

    private static void DrugCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.drugs == null)
        {
            return;
        }
        string label = pawn.drugs.CurrentPolicy != null ? pawn.drugs.CurrentPolicy.label : "";
        PolicyFace(cell, label, false, Theme.HighlightBlue, () => MenuDrugs(targets), null);
    }

    private static void MenuDrugs(List<Pawn> targets)
    {
        OpenPicker(ColumnLabel("DrugPolicy"), AssignWidgets.Drugs,
            Current.Game.drugPolicyDatabase.AllPolicies,
            p => p.label,
            p => p.drugs != null ? p.drugs.CurrentPolicy : null,
            (p, v) => p.drugs.CurrentPolicy = v,
            () => Find.WindowStack.Add(new Dialog_ManageDrugPolicies(null)),
            null, targets, Theme.HighlightBlue, null, false, null);
    }

    // ---------------------------------------------------------------- reading

    private static void ReadingCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.reading == null)
        {
            return;
        }
        string label = pawn.reading.CurrentPolicy != null ? pawn.reading.CurrentPolicy.label : "";
        PolicyFace(cell, label, false, Theme.HighlightGray, () => MenuReading(targets), null);
    }

    private static void MenuReading(List<Pawn> targets)
    {
        OpenPicker(ColumnLabel("Reading"), AssignWidgets.Reading,
            Current.Game.readingPolicyDatabase.AllReadingPolicies,
            p => p.label,
            p => p.reading != null ? p.reading.CurrentPolicy : null,
            (p, v) => p.reading.CurrentPolicy = v,
            () => Find.WindowStack.Add(new Dialog_ManageReadingPolicies(null)),
            null, targets, Theme.HighlightGray, null, false, null);
    }

    // ---------------------------------------------------------------- medical care

    private static void CareCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.playerSettings == null)
        {
            return;
        }
        MedicalCareCategory care = pawn.playerSettings.medCare;
        Color color;
        Texture2D icon = CareLooks.Icon(care, out color);
        ArtFace(cell, icon, Color.white, CareLooks.Label(care), () => MenuCare(targets));
    }

    private static void MenuCare(List<Pawn> targets)
    {
        OpenPicker("UIRethemedAssign_Care".Translate().ToString(), AssignWidgets.Care, CareLooks.Levels(),
            c => CareLooks.Label(c),
            p => p.playerSettings != null ? p.playerSettings.medCare : MedicalCareCategory.NoCare,
            (p, v) =>
            {
                if (p.playerSettings != null)
                {
                    p.playerSettings.medCare = v;
                }
            },
            null, null, targets, Theme.HighlightGreen,
            c =>
            {
                Color ignored;
                return CareLooks.Icon(c, out ignored);
            },
            true, null);
    }

    // ---------------------------------------------------------------- hostility

    private static void HostilityCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.playerSettings == null || !pawn.RaceProps.Humanlike)
        {
            return;
        }
        HostilityResponseMode mode = pawn.playerSettings.hostilityResponse;
        IconFace(cell, AssignWidgets.ForHostility(mode), AssignWidgets.ColorFor(mode), mode.GetLabel(),
            () => MenuHostility(targets));
    }

    private static void MenuHostility(List<Pawn> targets)
    {
        OpenPicker("UIRethemedAssign_Hostility".Translate().ToString(), AssignWidgets.Hostility,
            new List<HostilityResponseMode> { HostilityResponseMode.Ignore, HostilityResponseMode.Attack, HostilityResponseMode.Flee },
            m => m.GetLabel(),
            p => p.playerSettings != null ? p.playerSettings.hostilityResponse : HostilityResponseMode.Ignore,
            (p, v) =>
            {
                if (p.playerSettings != null)
                {
                    p.playerSettings.hostilityResponse = v;
                }
            },
            null, null, targets, Theme.HighlightGray, m => AssignWidgets.ForHostility(m), false, m => AssignWidgets.ColorFor(m));
    }

    // ---------------------------------------------------------------- ideology and xenotype

    private static void IdeoCell(Rect cell, Pawn pawn)
    {
        if (!ModsConfig.IdeologyActive)
        {
            return;
        }
        Ideo ideo = pawn.Ideo;
        if (ideo == null)
        {
            return;
        }
        ArtFace(cell, ideo.Icon, ideo.Color, ideo.name, () =>
        {
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Ideos);
            IdeoUIUtility.OpenIdeoInfo(ideo);
        });
    }

    private static void XenotypeCell(Rect cell, Pawn pawn)
    {
        if (pawn.genes == null)
        {
            return;
        }
        Texture2D icon = pawn.genes.XenotypeIcon;
        if (icon == null)
        {
            return;
        }
        ArtFace(cell, icon, XenotypeDef.IconColor, pawn.genes.XenotypeLabelCap.ToString(), null);
    }

    // ---------------------------------------------------------------- carry

    private static void CarryCell(Rect cell, Pawn pawn, List<Pawn> targets)
    {
        if (pawn.inventoryStock == null)
        {
            return;
        }
        InventoryStockGroupDef group = InventoryStockGroupDefOf.Medicine;
        ThingDef thing = pawn.inventoryStock.GetDesiredThingForGroup(group);
        int count = pawn.inventoryStock.GetDesiredCountForGroup(group);
        float third = Mathf.Floor(cell.width * 0.36f);
        Rect left = new Rect(cell.x, cell.y + FacePadY, third, cell.height - FacePadY * 2f);
        Rect right = new Rect(left.xMax + 4f, left.y, cell.width - third - 4f, left.height);
        CoreWidgets.Card(left, false, null);
        if (thing != null)
        {
            GUI.color = thing.uiIconColor;
            GUI.DrawTexture(new Rect(Mathf.Round(left.center.x - 9f), Mathf.Round(left.center.y - 9f), 18f, 18f), thing.uiIcon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
        if (Mouse.IsOver(left))
        {
            CoreWidgets.Tip(left, thing != null ? thing.LabelCap.ToString() : "", "UIRethemedAssign_CarryTip".Translate().ToString());
            if (Widgets.ButtonInvisible(left))
            {
                MenuCarryThing(targets, group);
            }
        }
        CoreWidgets.Card(right, false, null);
        Theme.Label(right, count.ToString(), TextAnchor.MiddleCenter, Theme.TextBright);
        if (Mouse.IsOver(right))
        {
            CoreWidgets.Tip(right, "UIRethemedAssign_CarryCount".Translate().ToString(), "UIRethemedAssign_CarryCountTip".Translate().ToString());
            if (Widgets.ButtonInvisible(right))
            {
                MenuCarryCount(targets, group);
            }
        }
    }

    private static void MenuCarryThing(List<Pawn> targets, InventoryStockGroupDef group)
    {
        OpenPicker("UIRethemedAssign_Carry".Translate().ToString(), AssignWidgets.Carry, group.thingDefs,
            t => t.LabelCap.ToString(),
            p => p.inventoryStock != null ? p.inventoryStock.GetDesiredThingForGroup(group) : null,
            (p, v) => p.inventoryStock.SetThingForGroup(group, v),
            null, null, targets, Theme.HighlightBlue, t => t.uiIcon, true, null);
    }

    private static void MenuCarryCount(List<Pawn> targets, InventoryStockGroupDef group)
    {
        List<int> counts = new List<int>();
        for (int i = group.min; i <= group.max; i++)
        {
            counts.Add(i);
        }
        OpenPicker("UIRethemedAssign_CarryCount".Translate().ToString(), AssignWidgets.Carry, counts,
            c => c.ToString(),
            p => p.inventoryStock != null ? p.inventoryStock.GetDesiredCountForGroup(group) : int.MinValue,
            (p, v) => p.inventoryStock.SetCountForGroup(group, v),
            null, null, targets, Theme.HighlightBlue, null, false, null);
    }

    // ---------------------------------------------------------------- another mod's column

    private static void UnknownCell(Rect cell, Pawn pawn, PawnColumnDef def, PawnTable table)
    {
        if (def.defName != null && def.defName.StartsWith("Gap", StringComparison.Ordinal))
        {
            return;
        }
        try
        {
            def.Worker.DoCell(cell, pawn, table);
        }
        catch (Exception ex)
        {
            Log.ErrorOnce("[UI Rethemed - Assign] a cell of the '" + def.defName + "' column could not be drawn: " + ex, def.shortHash ^ 0x5A11);
        }
    }

    // ---------------------------------------------------------------- the faces

    private static void PolicyFace(Rect cell, string label, bool lit, Color accent, Action open, string tip)
    {
        Rect face = new Rect(cell.x, cell.y + FacePadY, cell.width, cell.height - FacePadY * 2f);
        CoreWidgets.Card(face, lit, accent);
        Rect text = new Rect(face.x + 8f, face.y, face.width - 8f - CaretWidth - 6f, face.height);
        if (text.width > 0f)
        {
            Theme.LabelTruncated(text, label ?? "", TextAnchor.MiddleLeft, lit ? Theme.TextGreen : Theme.TextBright);
        }
        CoreWidgets.DrawIcon(new Rect(face.xMax - CaretWidth - 4f, Mathf.Round(face.center.y - 5f), 10f, 10f), AssignWidgets.Caret, Theme.TextDim);
        if (!Mouse.IsOver(face))
        {
            return;
        }
        string body = tip ?? "UIRethemedAssign_ClickToChange".Translate().ToString();
        CoreWidgets.Tip(face, label, body);
        if (open != null && Widgets.ButtonInvisible(face))
        {
            open();
        }
    }

    /// <summary>
    /// An icon column's cell: the picture plain, as the rest of the series draws icons in a row, with
    /// a soft well behind it only while the mouse is over it.
    /// </summary>
    private static void IconFace(Rect cell, Texture icon, Color tint, string label, Action open)
    {
        bool over = Mouse.IsOver(cell);
        Rect slot = new Rect(Mathf.Round(cell.center.x - IconSize / 2f), Mathf.Round(cell.center.y - IconSize / 2f), IconSize, IconSize);
        if (over)
        {
            Rounded.Fill(slot.ContractedBy(-3f), new Color(1f, 1f, 1f, 0.06f));
        }
        if (icon != null)
        {
            GUI.color = tint;
            GUI.DrawTexture(slot.ContractedBy(2f), icon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
        if (over)
        {
            CoreWidgets.Tip(cell, label, open != null ? "UIRethemedAssign_ClickToChange".Translate().ToString() : null);
            if (open != null && Widgets.ButtonInvisible(cell))
            {
                open();
            }
        }
    }

    private static void ArtFace(Rect cell, Texture icon, Color tint, string label, Action open)
    {
        IconFace(cell, icon, tint, label, open);
    }

    private static string ColumnLabel(string defName)
    {
        PawnColumnDef def = DefDatabase<PawnColumnDef>.GetNamedSilentFail(defName);
        return def != null ? def.LabelCap.ToString() : defName;
    }

    // ---------------------------------------------------------------- the card menu

    private static void OpenPicker<T>(string title, Texture icon, IList<T> all, Func<T, string> labelOf,
        Func<Pawn, T> currentOf, Action<Pawn, T> setOf, Action manage, List<ChoiceItem> extras,
        List<Pawn> targets, Color accent, Func<T, Texture> iconOf, bool iconAsIs, Func<T, Color> colorOf)
    {
        List<Pawn> who = new List<Pawn>(targets);
        string whoText = who.Count == 1 ? who[0].LabelShortCap : "UIRethemedAssign_Picked".Translate(who.Count).ToString();
        string menuTitle = BulkBar.MenuTitle(title, whoText);
        List<ChoiceSection> sections = new List<ChoiceSection>();
        ChoiceSection list = new ChoiceSection();
        for (int i = 0; i < all.Count; i++)
        {
            T value = all[i];
            int on = 0;
            for (int j = 0; j < who.Count; j++)
            {
                T current = currentOf(who[j]);
                if (current != null && ReferenceEquals(current, value))
                {
                    on++;
                }
            }
            Texture itemIcon = iconOf != null ? iconOf(value) : null;
            Color itemColor = colorOf != null ? colorOf(value) : accent;
            T local = value;
            ChoiceItem item = new ChoiceItem
            {
                label = labelOf(local),
                icon = itemIcon,
                iconAsIs = iconAsIs,
                accent = itemColor,
                on = on > 0 && on == who.Count,
                partial = on > 0 && on < who.Count,
                enabled = who.Count > 0,
                action = () =>
                {
                    for (int k = 0; k < who.Count; k++)
                    {
                        setOf(who[k], local);
                    }
                }
            };
            item.Counted(on, who.Count);
            list.items.Add(item);
        }
        sections.Add(list);
        ChoiceSection more = new ChoiceSection();
        if (manage != null)
        {
            more.items.Add(new ChoiceItem
            {
                label = "AssignTabEdit".Translate().ToString() + "...",
                icon = AssignWidgets.Edit,
                accent = Theme.HighlightBlue,
                always = true,
                action = manage
            });
        }
        if (extras != null)
        {
            more.items.AddRange(extras);
        }
        if (more.items.Count > 0)
        {
            sections.Add(more);
        }
        Find.WindowStack.Add(new ChoiceMenu(menuTitle, icon, () => sections));
    }
}
