using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The pictures the tab draws with, all of them Core's own so the tab shows what the rest of the
/// series shows for the same thing: shirts for apparel, a pill for drugs, and so on.
/// </summary>
[StaticConstructorOnStartup]
internal static class AssignWidgets
{
    public static readonly Texture2D Title = CoreWidgets.Icon("clipboard-text");
    public static readonly Texture2D Colonists = CoreWidgets.Icon("users-three");
    public static readonly Texture2D Apparel = CoreWidgets.Icon("t-shirt");
    public static readonly Texture2D Food = CoreWidgets.Icon("fork-knife");
    public static readonly Texture2D Drugs = CoreWidgets.Icon("pill");
    public static readonly Texture2D Reading = CoreWidgets.Icon("book-open");
    public static readonly Texture2D Care = CoreWidgets.Icon("first-aid-kit");
    public static readonly Texture2D Hostility = CoreWidgets.Icon("crosshair");
    public static readonly Texture2D Ideo = CoreWidgets.Icon("church");
    public static readonly Texture2D Xenotype = CoreWidgets.Icon("dna");
    public static readonly Texture2D Carry = CoreWidgets.Icon("backpack");
    public static readonly Texture2D Caret = CoreWidgets.Icon("caret-down");
    public static readonly Texture2D Edit = CoreWidgets.Icon("pencil-simple");
    public static readonly Texture2D Help = CoreWidgets.Icon("question");

    public static readonly Texture2D Flee = CoreWidgets.Icon("person-simple-run");
    public static readonly Texture2D Attack = CoreWidgets.Icon("crosshair-simple");
    public static readonly Texture2D Ignore = CoreWidgets.Icon("prohibit");

    /// <summary>The picture a column wears in the heading strip, or null for a column another mod adds.</summary>
    public static Texture2D ForColumn(PawnColumnDef def)
    {
        switch (def.defName)
        {
            case "MedicalCare": return Care;
            case "HostilityResponse": return Hostility;
            case "Ideo": return Ideo;
            case "Xenotype": return Xenotype;
            case "Carry": return Carry;
            case "Outfit": return Apparel;
            case "FoodRestriction": return Food;
            case "DrugPolicy": return Drugs;
            case "Reading": return Reading;
            default: return null;
        }
    }

    public static Texture2D ForHostility(HostilityResponseMode mode)
    {
        switch (mode)
        {
            case HostilityResponseMode.Attack: return Attack;
            case HostilityResponseMode.Flee: return Flee;
            default: return Ignore;
        }
    }

    public static Color ColorFor(HostilityResponseMode mode)
    {
        switch (mode)
        {
            case HostilityResponseMode.Attack: return Theme.HighlightRed;
            case HostilityResponseMode.Flee: return Theme.HighlightYellow;
            default: return Theme.HighlightGray;
        }
    }
}
