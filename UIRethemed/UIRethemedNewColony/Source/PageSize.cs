using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// The character page at the size the player laid the layout out for: 1010 x 820. The game asks for
/// a size that follows the screen, which at 1080p is about 1018 x 725 - twelve pixels wider and a
/// hundred shorter than the layout, so the card and the summary never sat exactly where the design
/// puts them.
///
/// Only this page is resized; every other Window keeps its own InitialSize.
/// </summary>
[HarmonyPatch]
internal static class Patch_Page_InitialSize
{
    private static MethodBase TargetMethod()
    {
        // InitialSize may be declared on Page or inherited from Window; take whichever one Page
        // resolves to, and the prefix only answers for the character page.
        return AccessTools.PropertyGetter(typeof(Page), "InitialSize");
    }

    private static bool Prefix(Page __instance, ref Vector2 __result)
    {
        if (!(__instance is Page_ConfigureStartingPawns))
        {
            return true;
        }
        // The layout is drawn for 1010 x 820, but a small screen must still show the whole window:
        // clamp to the screen rather than let the foot fall off the bottom edge.
        float width = Mathf.Min(1010f, UI.screenWidth - 40f);
        float height = Mathf.Min(820f, UI.screenHeight - 40f);
        __result = new Vector2(width, height);
        return false;
    }
}
