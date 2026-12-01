using HarmonyLib;
using RimWorld;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The tab follows its settings while it is open: change the size in the settings and the tab
/// resizes, and a colonist joining or leaving changes the height when the window fits its rows.
/// </summary>
[HarmonyPatch(typeof(Window), "WindowUpdate")]
internal static class Patch_Window_WindowUpdate
{
    private static void Postfix(Window __instance)
    {
        if (__instance is MainTabWindow_AssignThemed assign && AssignTab.Themed(assign))
        {
            UIRethemedAssignMod.Settings.size.Follow(assign, AssignTab.SizeFor(assign));
        }
    }
}
