using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The options window draws: Core's window instead of the game's, and the game's own categories,
/// rows and OK button left entirely to the game so nothing an option does changes.
/// </summary>
[HarmonyPatch(typeof(Dialog_Options), "DoWindowContents")]
internal static class Patch_Dialog_Options_DoWindowContents
{
    [HarmonyPriority(800)]
    private static bool Prefix(Dialog_Options __instance, Rect inRect)
    {
        if (!OptionsTab.On)
        {
            return true;
        }
        __instance.doWindowBackground = false;
        if (OptionsTab.Draw(__instance, inRect))
        {
            return false;
        }
        __instance.doWindowBackground = true;
        return true;
    }
}

[HarmonyPatch(typeof(Dialog_Options), "InitialSize", MethodType.Getter)]
internal static class Patch_Dialog_Options_InitialSize
{
    private static void Postfix(ref Vector2 __result)
    {
        if (OptionsTab.On)
        {
            __result = OptionsTab.Size;
        }
    }
}

[HarmonyPatch(typeof(Dialog_Options), "PostOpen")]
internal static class Patch_Dialog_Options_PostOpen
{
    private static void Postfix(Dialog_Options __instance)
    {
        bool themed = OptionsTab.On;
        __instance.doWindowBackground = !themed;
        __instance.doCloseX = !themed;
        __instance.drawShadow = !themed;
        if (themed)
        {
            OptionsTab.Opened();
        }
    }
}

/// <summary>
/// The theme's window is drawn at the whole window rect, so the game's own margin is off while the
/// window is themed (its background and its square shadow are off too).
/// </summary>
[HarmonyPatch(typeof(Window), "Margin", MethodType.Getter)]
internal static class Patch_Window_Margin
{
    private static void Postfix(Window __instance, ref float __result)
    {
        if (__instance is Dialog_Options && OptionsTab.On)
        {
            __result = 0f;
        }
    }
}
